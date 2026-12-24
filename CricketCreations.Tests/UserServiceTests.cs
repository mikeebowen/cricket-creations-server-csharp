using System;
using System.Security.Claims;
using System.Threading.Tasks;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreations.Services;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using CricketCreationsRepository.Repositories;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class UserServiceTests
    {
        private readonly Mock<IUserRepository> _userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
        private readonly Mock<IJwtService> _jwtService = new Mock<IJwtService>(MockBehavior.Strict);

        [Fact]
        public async Task CheckPassword_InvalidCredentials_DoesNotIssueTokens()
        {
            _userRepository.Setup(repository => repository.CheckPassword("reader", "incorrect"))
                .ReturnsAsync((UserDTO)null);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            User result = await service.CheckPassword("reader", "incorrect");

            Assert.Null(result);
            _userRepository.Verify(repository => repository.CheckPassword("reader", "incorrect"), Times.Once);
            _userRepository.VerifyNoOtherCalls();
            _jwtService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task CheckPassword_ValidCredentials_ReturnsTokensAndPersistsRefreshToken()
        {
            UserDTO user = new UserDTO
            {
                Id = 42,
                Name = "Test",
                Surname = "Reader",
                UserName = "reader",
                Email = "reader@example.test",
                Salt = new byte[16],
            };
            const string refreshToken = "test-refresh-token";
            string expectedHash = UserRepository.HashPassword(refreshToken, user.Salt);
            DateTime earliestExpiration = DateTime.Now.AddDays(7);
            _userRepository.Setup(repository => repository.CheckPassword("reader", "correct"))
                .ReturnsAsync(user);
            _jwtService.Setup(service => service.GenerateSecurityToken(user)).Returns("test-access-token");
            _jwtService.Setup(service => service.GenerateRefreshToken()).Returns(refreshToken);
            _userRepository.Setup(repository => repository.Update(It.Is<UserDTO>(
                updated => updated.Id == 42 && updated.RefreshToken == expectedHash
                    && updated.RefreshTokenExpiration >= earliestExpiration)))
                .ReturnsAsync(user);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            User result = await service.CheckPassword("reader", "correct");

            Assert.NotNull(result);
            Assert.Equal(42, result.Id);
            Assert.Equal("test-access-token", result.Token);
            Assert.Equal(refreshToken, result.RefreshToken);
            Assert.InRange(result.RefreshTokenExpiration, earliestExpiration, DateTime.Now.AddDays(7));
            _userRepository.Verify(repository => repository.CheckPassword("reader", "correct"), Times.Once);
            _userRepository.Verify(
                repository => repository.Update(It.Is<UserDTO>(
                    updated => updated.Id == 42 && updated.RefreshToken == expectedHash
                        && updated.RefreshTokenExpiration == result.RefreshTokenExpiration)),
                Times.Once);
            _jwtService.Verify(service => service.GenerateSecurityToken(user), Times.Once);
            _jwtService.Verify(service => service.GenerateRefreshToken(), Times.Once);
            _userRepository.VerifyNoOtherCalls();
            _jwtService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task CheckRefreshToken_InvalidToken_DoesNotIssueTokens()
        {
            _userRepository.Setup(repository => repository.CheckRefreshToken(42, "invalid"))
                .ReturnsAsync((UserDTO)null);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            AuthenticationResponse result = await service.CheckRefreshToken(42, "invalid");

            Assert.Null(result);
            _userRepository.Verify(repository => repository.CheckRefreshToken(42, "invalid"), Times.Once);
            _userRepository.VerifyNoOtherCalls();
            _jwtService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ValidateResetCode_InvalidCode_DoesNotIssueTokens()
        {
            _userRepository.Setup(repository => repository.ValidateResetCode(42, "invalid"))
                .ReturnsAsync((UserDTO)null);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            User result = await service.ValidateResetCode(42, "invalid");

            Assert.Null(result);
            _userRepository.Verify(repository => repository.ValidateResetCode(42, "invalid"), Times.Once);
            _userRepository.VerifyNoOtherCalls();
            _jwtService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ValidateResetCode_MissingCodeIsCountedByRepository()
        {
            _userRepository.Setup(repository => repository.ValidateResetCode(42, null))
                .ReturnsAsync((UserDTO)null);

            Assert.Null(await new UserService(_userRepository.Object, _jwtService.Object).ValidateResetCode(42, null));
            _userRepository.Verify(repository => repository.ValidateResetCode(42, null), Times.Once);
            _jwtService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Update_UsesAuthenticatedUserId()
        {
            NewUser request = new NewUser
            {
                Name = "Updated",
                Surname = "Reader",
                UserName = "updated-reader",
                Email = "updated@example.test",
            };
            _userRepository.Setup(repository => repository.Update(It.Is<UserDTO>(
                updated => updated.Id == 42 && updated.Name == request.Name
                    && updated.Email == request.Email)))
                .ReturnsAsync((UserDTO updated) => updated);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            User result = await service.Update(request, 42);

            Assert.NotNull(result);
            Assert.Equal(42, result.Id);
            Assert.Equal(request.Name, result.Name);
            Assert.Equal(request.Email, result.Email);
            _userRepository.Verify(
                repository => repository.Update(It.Is<UserDTO>(
                    updated => updated.Id == 42 && updated.Name == request.Name
                        && updated.Email == request.Email)),
                Times.Once);
            _userRepository.VerifyNoOtherCalls();
            _jwtService.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("Id", "42", true, 42)]
        [InlineData("id", "42", true, 42)]
        [InlineData("Id", "bad", false, 0)]
        [InlineData("other", "42", false, 0)]
        public void GetId_ReadsOnlyParseableIdentityClaim(string type, string value, bool valid, int expectedId)
        {
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);
            ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(type, value) }));

            Assert.Equal((valid, expectedId), service.GetId(principal));
        }

        [Theory]
        [InlineData("create")]
        [InlineData("refresh")]
        [InlineData("reset")]
        public async Task AcceptedAuthentication_PersistsRotatedTokenBeforeReturning(string operation)
        {
            UserDTO user = new UserDTO { Id = 42, Salt = new byte[16], Avatar = "SGVsbG8=" };
            NewUser request = new NewUser { UserName = "reader", Password = "test-password" };
            _userRepository.Setup(repository => repository.Create(It.Is<UserDTO>(value => value.UserName == "reader"), "test-password")).ReturnsAsync(user);
            _userRepository.Setup(repository => repository.CheckRefreshToken(42, "old-refresh")).ReturnsAsync(user);
            _userRepository.Setup(repository => repository.ValidateResetCode(42, "valid-code")).ReturnsAsync(user);
            _jwtService.Setup(service => service.GenerateSecurityToken(user)).Returns("new-access");
            _jwtService.Setup(service => service.GenerateRefreshToken()).Returns("new-refresh");
            TaskCompletionSource<UserDTO> persistence = new TaskCompletionSource<UserDTO>(TaskCreationOptions.RunContinuationsAsynchronously);
            _userRepository.Setup(repository => repository.Update(user)).Returns(persistence.Task);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            if (operation == "refresh")
            {
                Task<AuthenticationResponse> authentication = service.CheckRefreshToken(42, "old-refresh");
                Assert.False(authentication.IsCompleted);
                persistence.SetResult(user);
                AuthenticationResponse result = await authentication;
                Assert.Equal("new-access", result.Token);
                Assert.Equal("new-refresh", result.RefreshToken);
                Assert.Equal(user.Avatar, result.Avatar);
            }
            else
            {
                Task<User> authentication = operation == "create" ? service.Create(request) : service.ValidateResetCode(42, "valid-code");
                Assert.False(authentication.IsCompleted);
                persistence.SetResult(user);
                User result = await authentication;
                Assert.Equal(42, result.Id);
                Assert.Equal("new-access", result.Token);
                Assert.Equal("new-refresh", result.RefreshToken);
            }

            Assert.Equal(UserRepository.HashPassword("new-refresh", user.Salt), user.RefreshToken);
            _userRepository.Verify(repository => repository.Update(user), Times.Once);
        }

        [Fact]
        public async Task TokenPersistenceFailure_PropagatesInsteadOfReturningAuthenticationSuccess()
        {
            UserDTO user = new UserDTO { Id = 42, Salt = new byte[16] };
            InvalidOperationException failure = new InvalidOperationException("persistence failed");
            _userRepository.Setup(repository => repository.CheckPassword("reader", "password")).ReturnsAsync(user);
            _jwtService.Setup(service => service.GenerateSecurityToken(user)).Returns("access");
            _jwtService.Setup(service => service.GenerateRefreshToken()).Returns("refresh");
            _userRepository.Setup(repository => repository.Update(user)).ThrowsAsync(failure);

            InvalidOperationException actual = await Assert.ThrowsAsync<InvalidOperationException>(
                () => new UserService(_userRepository.Object, _jwtService.Object).CheckPassword("reader", "password"));
            Assert.Same(failure, actual);
        }

        [Fact]
        public async Task RejectedRegistration_DoesNotIssueTokens()
        {
            _userRepository.Setup(repository => repository.Create(It.IsAny<UserDTO>(), "password")).ReturnsAsync((UserDTO)null);

            Assert.Null(await new UserService(_userRepository.Object, _jwtService.Object).Create(new NewUser { Password = "password" }));
            _jwtService.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task UserOperations_PreserveRepositoryOutcomes(bool found)
        {
            _userRepository.Setup(repository => repository.GetUser(42)).ReturnsAsync(found ? new UserDTO { Id = 42, UserName = "reader" } : null);
            _userRepository.Setup(repository => repository.IsValidId(42)).ReturnsAsync(found);
            _userRepository.Setup(repository => repository.UpdatePassword(42, "replacement")).ReturnsAsync(found);
            _userRepository.Setup(repository => repository.Logout(42)).ReturnsAsync(found);
            _userRepository.Setup(repository => repository.SetResetPasswordCode("reader@example.test")).ReturnsAsync(found);
            UserService service = new UserService(_userRepository.Object, _jwtService.Object);

            User result = await service.GetUser(42);

            Assert.Equal(found, result != null);
            if (found)
            {
                Assert.Equal("reader", result.UserName);
            }

            Assert.Equal(found, await service.IsValidId(42));
            Assert.Equal(found, await service.UpdatePassword(42, "replacement"));
            Assert.Equal(found, await service.Logout(42));
            Assert.Equal(found, await service.SetResetPasswordCode("reader@example.test"));
            _userRepository.VerifyAll();
            _jwtService.VerifyNoOtherCalls();
        }
    }
}
