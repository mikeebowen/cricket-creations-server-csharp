using System;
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
    }
}
