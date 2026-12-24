using System;
using System.Threading;
using System.Threading.Tasks;
using CricketCreationsDatabase;
using CricketCreationsDatabase.Models;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using CricketCreationsRepository.Repositories;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class UserRepositoryTests
    {
        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        public async Task ValidateResetCode_RequiresExpirationAfterCurrentTime(int expirationOffsetTicks, bool accepted)
        {
            const string resetCode = "1234567";
            DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Local);
            DateTime expiration = now.AddTicks(expirationOffsetTicks);
            User user = new User
            {
                Id = 42,
                Salt = new byte[] { 1, 2, 3, 4 },
                ResetCodeExpiration = expiration,
            };
            user.ResetCode = UserRepository.HashPassword(resetCode, user.Salt);
            string originalCode = user.ResetCode;

            Mock<DbSet<User>> users = new Mock<DbSet<User>>();
            users.Setup(set => set.FindAsync(It.IsAny<object[]>()))
                .ReturnsAsync(user);
            Mock<CricketCreationsContext> context = new Mock<CricketCreationsContext>();
            context.Object.User = users.Object;
            context.Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            Mock<IDatabaseManager> database = new Mock<IDatabaseManager>();
            database.SetupGet(manager => manager.Instance).Returns(context.Object);
            UserRepository repository = new UserRepository(database.Object, () => now);

            UserDTO result = await repository.ValidateResetCode(user.Id, resetCode);

            if (accepted)
            {
                Assert.NotNull(result);
                Assert.Equal(user.Id, result.Id);
                Assert.Null(user.ResetCode);
                Assert.True(user.ResetCodeExpiration < now);
            }
            else
            {
                Assert.Null(result);
                Assert.Equal(originalCode, user.ResetCode);
                Assert.Equal(expiration, user.ResetCodeExpiration);
            }

            context.Verify(db => db.SaveChangesAsync(It.IsAny<CancellationToken>()), accepted ? Times.Once() : Times.Never());
        }
    }
}
