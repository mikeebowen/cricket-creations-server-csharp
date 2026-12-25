using System;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreations.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class PasswordResetWorkerTests
    {
        [Fact]
        public async Task Controller_ReturnsWhileDeliveryIsPending()
        {
            PasswordResetQueue queue = new PasswordResetQueue();
            Mock<ILoggerService> logger = new Mock<ILoggerService>(MockBehavior.Strict);
            Mock<IUserService> user = new Mock<IUserService>(MockBehavior.Strict);
            TaskCompletionSource<bool> started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> delivery = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            user.Setup(value => value.SetResetPasswordCode("reader@example.test")).Returns(() =>
            {
                started.SetResult(true);
                return delivery.Task;
            });
            user.Setup(value => value.SetResetPasswordCode("other@example.test")).ReturnsAsync(false);
            ServiceCollection services = new ServiceCollection();
            services.AddScoped(_ => user.Object);
            using ServiceProvider provider = services.BuildServiceProvider();
            PasswordResetWorker worker = new PasswordResetWorker(queue, provider.GetRequiredService<IServiceScopeFactory>(), logger.Object);
            UserController controller = new UserController(user.Object, logger.Object, queue);

            await worker.StartAsync(default);
            try
            {
                Assert.IsType<OkResult>(controller.SetResetCode(new PasswordReset { EmailAddress = "reader@example.test" }));
                await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.False(delivery.Task.IsCompleted);
                Assert.IsType<OkResult>(controller.SetResetCode(new PasswordReset { EmailAddress = "other@example.test" }));
            }
            finally
            {
                delivery.SetResult(true);
                await worker.StopAsync(default);
                worker.Dispose();
            }
        }

        [Fact]
        public async Task Worker_LogsFailureAndProcessesNextRequestInNewScope()
        {
            PasswordResetQueue queue = new PasswordResetQueue();
            Exception failure = new InvalidOperationException("delivery failed");
            Mock<ILoggerService> logger = new Mock<ILoggerService>(MockBehavior.Strict);
            logger.Setup(value => value.Error(failure)).Returns(new StatusCodeResult(500));
            TaskCompletionSource<bool> completed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            int scopes = 0;
            ServiceCollection services = new ServiceCollection();
            services.AddScoped<IUserService>(_ =>
            {
                scopes++;
                Mock<IUserService> user = new Mock<IUserService>(MockBehavior.Strict);
                user.Setup(value => value.SetResetPasswordCode("first@example.test")).ThrowsAsync(failure);
                user.Setup(value => value.SetResetPasswordCode("second@example.test"))
                    .Returns(() =>
                    {
                        completed.SetResult(true);
                        return Task.FromResult(false);
                    });
                return user.Object;
            });
            using ServiceProvider provider = services.BuildServiceProvider();
            PasswordResetWorker worker = new PasswordResetWorker(queue, provider.GetRequiredService<IServiceScopeFactory>(), logger.Object);
            queue.TryEnqueue("first@example.test");
            queue.TryEnqueue("second@example.test");

            await worker.StartAsync(default);
            try
            {
                await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
            finally
            {
                await worker.StopAsync(default);
                worker.Dispose();
            }

            Assert.Equal(2, scopes);
            logger.Verify(value => value.Error(failure), Times.Once);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Worker_ProcessesBothExistingAndUnknownAccounts(bool found)
        {
            PasswordResetQueue queue = new PasswordResetQueue();
            Mock<ILoggerService> logger = new Mock<ILoggerService>(MockBehavior.Strict);
            TaskCompletionSource<bool> completed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Mock<IUserService> user = new Mock<IUserService>(MockBehavior.Strict);
            user.Setup(value => value.SetResetPasswordCode("reader@example.test"))
                .Returns(() =>
                {
                    completed.SetResult(true);
                    return Task.FromResult(found);
                });
            ServiceCollection services = new ServiceCollection();
            services.AddScoped(_ => user.Object);
            using ServiceProvider provider = services.BuildServiceProvider();
            PasswordResetWorker worker = new PasswordResetWorker(queue, provider.GetRequiredService<IServiceScopeFactory>(), logger.Object);
            queue.TryEnqueue("reader@example.test");

            await worker.StartAsync(default);
            try
            {
                await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
            finally
            {
                await worker.StopAsync(default);
                worker.Dispose();
            }

            user.Verify(value => value.SetResetPasswordCode("reader@example.test"), Times.Once);
            logger.VerifyNoOtherCalls();
        }
    }
}
