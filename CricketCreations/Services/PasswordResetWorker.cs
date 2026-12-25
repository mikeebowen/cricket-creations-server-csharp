using System;
using System.Threading;
using System.Threading.Tasks;
using CricketCreations.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CricketCreations.Services
{
    public class PasswordResetWorker : BackgroundService
    {
        private readonly PasswordResetQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILoggerService _logger;

        public PasswordResetWorker(PasswordResetQueue queue, IServiceScopeFactory scopeFactory, ILoggerService logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                string emailAddress;
                try
                {
                    emailAddress = await _queue.DequeueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    using IServiceScope scope = _scopeFactory.CreateScope();
                    IUserService userService = scope.ServiceProvider.GetRequiredService<IUserService>();
                    await userService.SetResetPasswordCode(emailAddress);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex);
                }
            }
        }
    }
}
