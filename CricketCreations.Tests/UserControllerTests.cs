using System;
using System.Threading;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreations.Services;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class UserControllerTests
    {
        private readonly Mock<IUserService> _users = new Mock<IUserService>(MockBehavior.Strict);
        private readonly Mock<ILoggerService> _logger = new Mock<ILoggerService>(MockBehavior.Strict);
        private readonly PasswordResetQueue _queue = new PasswordResetQueue();

        [Theory]
        [InlineData("login", true)]
        [InlineData("login", false)]
        [InlineData("refresh", true)]
        [InlineData("refresh", false)]
        [InlineData("reset", true)]
        [InlineData("reset", false)]
        public async Task Authentication_ReturnsUserOrExplicitRejection(string action, bool accepted)
        {
            User user = new User { Id = 42, Token = "test-token" };
            AuthenticationResponse refreshed = new AuthenticationResponse { Token = "new-token" };
            _users.Setup(service => service.CheckPassword("reader", "password")).ReturnsAsync(accepted ? user : null);
            _users.Setup(service => service.CheckRefreshToken(42, "refresh")).ReturnsAsync(accepted ? refreshed : null);
            _users.Setup(service => service.ValidateResetCode(42, "code")).ReturnsAsync(accepted ? user : null);

            IActionResult result = await Invoke(CreateController(), action);

            if (accepted)
            {
                Assert.Same(action == "refresh" ? (object)refreshed : user, Assert.IsType<OkObjectResult>(result).Value);
            }
            else
            {
                Assert.Equal(
                    action == "refresh" ? "Token authentication failed" : "Login failed",
                    Assert.IsType<UnauthorizedObjectResult>(result).Value);
            }
        }

        [Fact]
        public async Task GetById_ReturnsServiceUser()
        {
            User user = new User { Id = 42 };
            _users.Setup(service => service.GetUser(42)).ReturnsAsync(user);

            Assert.Same(user, Assert.IsType<OkObjectResult>(await CreateController().Get(42)).Value);
        }

        [Theory]
        [InlineData("update")]
        [InlineData("password")]
        [InlineData("logout")]
        public async Task MissingIdentity_DoesNotMutateUser(string action)
        {
            _users.Setup(service => service.GetId(null)).Returns((false, 0));

            Assert.IsType<BadRequestResult>(await Invoke(CreateController(), action));

            _users.Verify(service => service.GetId(null), Times.Once);
            _users.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(true, 204)]
        [InlineData(false, 500)]
        public async Task Patch_ReturnsUpdateOutcome(bool updated, int status)
        {
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _users.Setup(service => service.Update(It.Is<NewUser>(user => user.Name == "Updated"), 42))
                .ReturnsAsync(updated ? new User { Id = 42 } : null);

            StatusCodeResult result = Assert.IsType<StatusCodeResult>(await Invoke(CreateController(), "update"));

            Assert.Equal(status, result.StatusCode);
        }

        [Theory]
        [InlineData(true, 200)]
        [InlineData(false, 400)]
        public async Task UpdatePassword_UsesAuthenticatedId(bool updated, int status)
        {
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _users.Setup(service => service.UpdatePassword(42, "replacement")).ReturnsAsync(updated);

            StatusCodeResult result = Assert.IsAssignableFrom<StatusCodeResult>(await Invoke(CreateController(), "password"));

            Assert.Equal(status, result.StatusCode);
            _users.Verify(service => service.UpdatePassword(42, "replacement"), Times.Once);
        }

        [Fact]
        public async Task Logout_UsesAuthenticatedId()
        {
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _users.Setup(service => service.Logout(42)).ReturnsAsync(true);

            Assert.Equal(204, Assert.IsType<StatusCodeResult>(await CreateController().Logout()).StatusCode);
            _users.Verify(service => service.Logout(42), Times.Once);
        }

        [Fact]
        public async Task SetResetCode_QueuesWithoutAccessingUserService()
        {
            IActionResult actionResult = await Invoke(CreateController(), "set-reset");

            Assert.IsType<OkResult>(actionResult);
            Assert.Equal("reader@example.test", await _queue.DequeueAsync(CancellationToken.None));
            _users.VerifyNoOtherCalls();
        }

        [Fact]
        public void SetResetCode_WhenQueueIsFull_LogsAndReturnsOk()
        {
            for (int i = 0; i < 256; i++)
            {
                Assert.True(_queue.TryEnqueue("reader@example.test"));
            }

            _logger.Setup(service => service.Error(It.IsAny<InvalidOperationException>())).Returns(new StatusCodeResult(500));

            Assert.IsType<OkResult>(CreateController().SetResetCode(new PasswordReset { EmailAddress = "reader@example.test" }));
            _logger.Verify(service => service.Error(It.IsAny<InvalidOperationException>()), Times.Once);
        }

        [Fact]
        public async Task ValidateResetCode_WhenLimited_Returns429WithRoundedRetryAfter()
        {
            _users.Setup(service => service.ValidateResetCode(42, "code"))
                .ThrowsAsync(new ResetCodeRateLimitException(TimeSpan.FromSeconds(60.1)));
            UserController controller = CreateController();
            controller.ControllerContext.HttpContext = new DefaultHttpContext();

            StatusCodeResult result = Assert.IsType<StatusCodeResult>(await Invoke(controller, "reset"));

            Assert.Equal(429, result.StatusCode);
            Assert.Equal("61", controller.Response.Headers.RetryAfter.ToString());
        }

        [Fact]
        public async Task ValidateResetCode_MissingCode_ReturnsUnauthorizedWithoutRepositoryAccess()
        {
            Mock<IUserRepository> repository = new Mock<IUserRepository>(MockBehavior.Strict);
            Mock<IJwtService> jwt = new Mock<IJwtService>(MockBehavior.Strict);
            UserController controller = new UserController(new UserService(repository.Object, jwt.Object), _logger.Object, _queue);

            IActionResult result = await controller.ValidateResetCode(42, new PasswordReset());

            Assert.Equal("Login failed", Assert.IsType<UnauthorizedObjectResult>(result).Value);
            repository.VerifyNoOtherCalls();
            jwt.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("get", false)]
        [InlineData("login", false)]
        [InlineData("refresh", false)]
        [InlineData("update", false)]
        [InlineData("logout", false)]
        [InlineData("reset", false)]
        [InlineData("update", true)]
        [InlineData("logout", true)]
        public async Task ServiceFailure_UsesControllerLoggingBoundary(string action, bool databaseFailure)
        {
            Exception failure = databaseFailure ? new DbUpdateException("write failed") : new InvalidOperationException("failed");
            _users.Setup(service => service.GetUser(42)).ThrowsAsync(failure);
            _users.Setup(service => service.CheckPassword("reader", "password")).ThrowsAsync(failure);
            _users.Setup(service => service.CheckRefreshToken(42, "refresh")).ThrowsAsync(failure);
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _users.Setup(service => service.Update(It.IsAny<NewUser>(), 42)).ThrowsAsync(failure);
            _users.Setup(service => service.Logout(42)).ThrowsAsync(failure);
            _users.Setup(service => service.ValidateResetCode(42, "code")).ThrowsAsync(failure);
            StatusCodeResult error = new StatusCodeResult(500);
            ObjectResult info = new ObjectResult("write failed") { StatusCode = 500 };
            if (databaseFailure)
            {
                _logger.Setup(service => service.Info((DbUpdateException)failure)).Returns(info);
            }
            else
            {
                _logger.Setup(service => service.Error(failure)).Returns(error);
            }

            Assert.Same(databaseFailure ? (IActionResult)info : error, await Invoke(CreateController(), action));
            _logger.VerifyAll();
        }

        private static Task<IActionResult> Invoke(UserController controller, string action)
        {
            return action switch
            {
                "get" => controller.Get(42),
                "login" => controller.Authenticate(new CheckPasswordRequest { UserName = "reader", Password = "password" }),
                "refresh" => controller.Refresh(new CheckRefreshTokenRequest { Id = 42, RefreshToken = "refresh" }),
                "update" => controller.Patch(new NewUser { Name = "Updated" }),
                "password" => controller.UpdatePassword(new NewUser { Password = "replacement" }),
                "logout" => controller.Logout(),
                "set-reset" => Task.FromResult(controller.SetResetCode(new PasswordReset { EmailAddress = "reader@example.test" })),
                "reset" => controller.ValidateResetCode(42, new PasswordReset { ResetCode = "code" }),
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            };
        }

        private UserController CreateController()
        {
            return new UserController(_users.Object, _logger.Object, _queue);
        }
    }
}
