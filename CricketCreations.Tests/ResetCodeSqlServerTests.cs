using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CricketCreationsDatabase;
using CricketCreationsDatabase.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using CricketCreationsRepository.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    [Collection("Process state")]
    public class ResetCodeSqlServerTests : IAsyncLifetime
    {
        private readonly DateTime _now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
        private string _originalConnectionString;
        private string _testConnectionString;
        private int _userId;

        public async Task InitializeAsync()
        {
            _originalConnectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            SqlConnectionStringBuilder connection = new SqlConnectionStringBuilder
            {
                DataSource = Environment.GetEnvironmentVariable("CRICKET_TEST_SQL_SERVER"),
                InitialCatalog = "CricketCreationsTests_" + Guid.NewGuid().ToString("N"),
                IntegratedSecurity = true,
                TrustServerCertificate = true,
            };
            _testConnectionString = connection.ConnectionString;
            Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", _testConnectionString);
            using CricketCreationsContext context = new CricketCreationsContext();
            await context.Database.MigrateAsync();
            User user = new User
            {
                UserName = "reset-test",
                Email = "reset-test@example.test",
                Name = "Reset",
                Surname = "Test",
                Password = "unused",
                Salt = new byte[] { 1, 2, 3, 4 },
                ResetCodeExpiration = _now.AddHours(1),
            };
            user.ResetCode = UserRepository.HashPassword("1234567", user.Salt);
            context.User.Add(user);
            await context.SaveChangesAsync();
            _userId = user.Id;
        }

        public async Task DisposeAsync()
        {
            try
            {
                if (_testConnectionString != null)
                {
                    Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", _testConnectionString);
                    using CricketCreationsContext context = new CricketCreationsContext();
                    await context.Database.EnsureDeletedAsync();
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", _originalConnectionString);
            }
        }

        [SqlServerFact]
        public async Task ConcurrentFailures_AllowOnlyFiveAttempts()
        {
            Task<bool>[] attempts = Enumerable.Range(0, 12).Select(async _ =>
            {
                using CricketCreationsContext context = new CricketCreationsContext();
                try
                {
                    Assert.Null(await CreateRepository(context, _now).ValidateResetCode(_userId, "incorrect"));
                    return true;
                }
                catch (ResetCodeRateLimitException)
                {
                    return false;
                }
            }).ToArray();

            bool[] results = await Task.WhenAll(attempts);

            Assert.Equal(5, results.Count(result => result));
            Assert.Equal(7, results.Count(result => !result));
            using CricketCreationsContext verification = new CricketCreationsContext();
            User user = await verification.User.FindAsync(_userId);
            Assert.Equal(5, user.ResetCodeFailedAttempts);
            Assert.Equal(_now.ToUniversalTime(), user.ResetCodeAttemptWindowStartUtc);
        }

        [SqlServerFact]
        public async Task Limit_PersistsAcrossContextsAndCodeReissue_ThenExpires()
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                using CricketCreationsContext context = new CricketCreationsContext();
                Assert.Null(await CreateRepository(context, _now).ValidateResetCode(_userId, "incorrect"));
            }

            using (CricketCreationsContext reissue = new CricketCreationsContext())
            {
                User user = await reissue.User.FindAsync(_userId);
                user.ResetCode = UserRepository.HashPassword("7654321", user.Salt);
                await reissue.SaveChangesAsync();
            }

            using (CricketCreationsContext limited = new CricketCreationsContext())
            {
                ResetCodeRateLimitException error = await Assert.ThrowsAsync<ResetCodeRateLimitException>(
                    () => CreateRepository(limited, _now.AddMinutes(10)).ValidateResetCode(_userId, "7654321"));
                Assert.Equal(TimeSpan.FromMinutes(5), error.RetryAfter);
            }

            using (CricketCreationsContext expired = new CricketCreationsContext())
            {
                UserDTO result = await CreateRepository(expired, _now.AddMinutes(15)).ValidateResetCode(_userId, "7654321");
                Assert.Equal(_userId, result.Id);
            }

            using CricketCreationsContext verification = new CricketCreationsContext();
            User saved = await verification.User.FindAsync(_userId);
            Assert.Null(saved.ResetCode);
            Assert.Equal(0, saved.ResetCodeFailedAttempts);
            Assert.Null(saved.ResetCodeAttemptWindowStartUtc);
        }

        [SqlServerFact]
        public async Task ProfileUpdate_DoesNotResetFailedAttemptWindow()
        {
            using (CricketCreationsContext attempt = new CricketCreationsContext())
            {
                Assert.Null(await CreateRepository(attempt, _now).ValidateResetCode(_userId, "incorrect"));
            }

            using (CricketCreationsContext update = new CricketCreationsContext())
            {
                await CreateRepository(update, _now).Update(new UserDTO { Id = _userId, Name = "Updated" });
            }

            using CricketCreationsContext verification = new CricketCreationsContext();
            User saved = await verification.User.FindAsync(_userId);
            Assert.Equal("Updated", saved.Name);
            Assert.Equal(1, saved.ResetCodeFailedAttempts);
            Assert.Equal(_now.ToUniversalTime(), saved.ResetCodeAttemptWindowStartUtc);
        }

        [SqlServerFact]
        public async Task UnknownUser_IsRejected()
        {
            using CricketCreationsContext context = new CricketCreationsContext();
            Assert.Null(await CreateRepository(context, _now).ValidateResetCode(int.MaxValue, "1234567"));
        }

        [SqlServerFact]
        public async Task CheckRefreshToken_UnknownUserThrowsKeyNotFoundException()
        {
            using CricketCreationsContext context = new CricketCreationsContext();

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => CreateRepository(context, _now).CheckRefreshToken(int.MaxValue, "refresh-token"));
        }

        private static UserRepository CreateRepository(CricketCreationsContext context, DateTime now)
        {
            Mock<IDatabaseManager> manager = new Mock<IDatabaseManager>();
            manager.SetupGet(value => value.Instance).Returns(context);
            return new UserRepository(manager.Object, () => now);
        }
    }
}
