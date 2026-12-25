using System;
using System.Net;
using System.Net.Http;
using CricketCreationsDatabase.Models;
using CricketCreationsRepository.Models;
using CricketCreationsRepository.Repositories;
using SendGrid;
using Xunit;

namespace CricketCreations.Tests
{
    public class UserRepositoryTests
    {
        private readonly DateTime _now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);

        [Fact]
        public void EnsurePasswordResetDeliverySucceeded_ThrowsForRejectedSendGridResponse()
        {
            using StringContent body = new StringContent("rejected");
            Response response = new Response(HttpStatusCode.BadRequest, body, null);

            PasswordResetDeliveryException error = Assert.Throws<PasswordResetDeliveryException>(
                () => UserRepository.EnsurePasswordResetDeliverySucceeded(response));

            Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
        }

        [Fact]
        public void EnsurePasswordResetDeliverySucceeded_AcceptsSuccessfulSendGridResponse()
        {
            using StringContent body = new StringContent("accepted");
            Response response = new Response(HttpStatusCode.Accepted, body, null);

            UserRepository.EnsurePasswordResetDeliverySucceeded(response);
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        public void ValidateResetCode_RequiresExpirationAfterCurrentTime(int expirationOffsetTicks, bool accepted)
        {
            User user = CreateUser();
            user.ResetCodeExpiration = _now.AddTicks(expirationOffsetTicks);
            DateTime expiration = user.ResetCodeExpiration;
            string originalCode = user.ResetCode;

            UserDTO result = UserRepository.ValidateResetCode(user, "1234567", _now);

            if (accepted)
            {
                Assert.NotNull(result);
                Assert.Equal(user.Id, result.Id);
                Assert.Null(user.ResetCode);
                Assert.True(user.ResetCodeExpiration < _now);
                Assert.Equal(0, user.ResetCodeFailedAttempts);
            }
            else
            {
                Assert.Null(result);
                Assert.Equal(originalCode, user.ResetCode);
                Assert.Equal(expiration, user.ResetCodeExpiration);
                Assert.Equal(1, user.ResetCodeFailedAttempts);
            }
        }

        [Fact]
        public void ValidateResetCode_BlocksAfterFiveFailuresUntilWindowEnds()
        {
            User user = CreateUser();
            for (int attempt = 0; attempt < 5; attempt++)
            {
                Assert.Null(UserRepository.ValidateResetCode(user, "incorrect", _now.AddMinutes(attempt)));
            }

            ResetCodeRateLimitException error = Assert.Throws<ResetCodeRateLimitException>(
                () => UserRepository.ValidateResetCode(user, "1234567", _now.AddMinutes(10)));
            Assert.Equal(TimeSpan.FromMinutes(5), error.RetryAfter);
            Assert.Equal(5, user.ResetCodeFailedAttempts);
            Assert.NotNull(UserRepository.ValidateResetCode(user, "1234567", _now.AddMinutes(15)));
            Assert.Equal(0, user.ResetCodeFailedAttempts);
            Assert.Null(user.ResetCodeAttemptWindowStartUtc);
        }

        [Fact]
        public void ValidateResetCode_ExpiredWindowStartsNewWindowOnFailure()
        {
            User user = CreateUser();
            Assert.Null(UserRepository.ValidateResetCode(user, null, _now));

            Assert.Null(UserRepository.ValidateResetCode(user, "incorrect", _now.AddMinutes(15)));

            Assert.Equal(1, user.ResetCodeFailedAttempts);
            Assert.Equal(_now.AddMinutes(15).ToUniversalTime(), user.ResetCodeAttemptWindowStartUtc);
        }

        [Fact]
        public void ValidateResetCode_SuccessClearsEarlierFailures()
        {
            User user = CreateUser();
            Assert.Null(UserRepository.ValidateResetCode(user, "incorrect", _now));

            Assert.NotNull(UserRepository.ValidateResetCode(user, "1234567", _now.AddMinutes(1)));

            Assert.Equal(0, user.ResetCodeFailedAttempts);
            Assert.Null(user.ResetCodeAttemptWindowStartUtc);
        }

        [Fact]
        public void ValidateResetCode_RejectsCodeAfterSuccessfulUse()
        {
            User user = CreateUser();

            Assert.NotNull(UserRepository.ValidateResetCode(user, "1234567", _now));

            Assert.Null(UserRepository.ValidateResetCode(user, "1234567", _now.AddMinutes(1)));
            Assert.Null(user.ResetCode);
            Assert.True(user.ResetCodeExpiration < _now.AddMinutes(1));
        }

        private User CreateUser()
        {
            User user = new User
            {
                Id = 42,
                Salt = new byte[] { 1, 2, 3, 4 },
                ResetCodeExpiration = _now.AddHours(1),
            };
            user.ResetCode = UserRepository.HashPassword("1234567", user.Salt);
            return user;
        }
    }
}
