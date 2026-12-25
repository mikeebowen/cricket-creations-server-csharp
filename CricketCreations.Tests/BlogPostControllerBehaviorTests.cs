using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Moq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CricketCreations.Tests
{
    public class BlogPostControllerBehaviorTests
    {
        private readonly Mock<IBlogPostService> _posts = new Mock<IBlogPostService>(MockBehavior.Strict);
        private readonly Mock<IUserService> _users = new Mock<IUserService>();
        private readonly Mock<ILoggerService> _logger = new Mock<ILoggerService>(MockBehavior.Strict);

        [Theory]
        [InlineData(false, null, false)]
        [InlineData(false, "12", false)]
        [InlineData(true, null, false)]
        [InlineData(false, null, true)]
        public async Task Listing_SelectsPublicAuthorOrOwnerRead(bool authenticated, string authorId, bool empty)
        {
            List<BlogPost> posts = empty ? new List<BlogPost>() : new List<BlogPost> { new BlogPost { Id = 7, Title = "Post" } };
            _users.Setup(service => service.GetId(null)).Returns((authenticated, authenticated ? 42 : 0));
            _users.Setup(service => service.IsValidId(12)).ReturnsAsync(true);
            _posts.Setup(service => service.GetCount()).ReturnsAsync(posts.Count);
            _posts.Setup(service => service.GetPublishedCount(12)).ReturnsAsync(posts.Count);
            _posts.Setup(service => service.GetCount(42)).ReturnsAsync(posts.Count);
            if (authenticated)
            {
                _posts.Setup(service => service.AdminRead(1, 10, 42)).ReturnsAsync(posts);
            }
            else if (authorId != null)
            {
                _posts.Setup(service => service.Read(1, 10, 12)).ReturnsAsync(posts);
            }
            else
            {
                _posts.Setup(service => service.Read(1, 10)).ReturnsAsync(posts);
            }

            IActionResult result = await CreateController().Get("1", "10", authorId);

            ResponseBody<List<BlogPost>> body = Assert.IsType<ResponseBody<List<BlogPost>>>(
                Assert.IsType<OkObjectResult>(result).Value);
            Assert.Equal(posts, body.Data);
            Assert.Equal(posts.Count, (int)JObject.Parse(body.GetJson())["meta"]["total"]);
            _posts.Verify(service => service.AdminRead(1, 10, 42), authenticated ? Times.Once() : Times.Never());
            _posts.Verify(service => service.Read(1, 10, 12), !authenticated && authorId != null ? Times.Once() : Times.Never());
            _posts.Verify(service => service.Read(1, 10), !authenticated && authorId == null ? Times.Once() : Times.Never());
        }

        [Theory]
        [InlineData("invalid")]
        [InlineData("12")]
        public async Task Listing_RejectsInvalidOrUnknownAuthor(string id)
        {
            _posts.Setup(service => service.GetCount()).ReturnsAsync(0);
            _posts.Setup(service => service.GetPublishedCount(12)).ReturnsAsync(0);
            _users.Setup(service => service.IsValidId(12)).ReturnsAsync(false);

            Assert.Equal(406, Assert.IsType<StatusCodeResult>(await CreateController().Get("1", "10", id)).StatusCode);
        }

        [Theory]
        [InlineData(false, null, "2", "2", 3, 200)]
        [InlineData(false, null, "3", "2", 3, 406)]
        [InlineData(false, "12", "2", "1", 1, 406)]
        [InlineData(true, "12", "2", "1", 2, 200)]
        [InlineData(true, null, "3", "1", 2, 406)]
        [InlineData(false, null, "2147483647", "2147483647", 1, 406)]
        [InlineData(false, null, "2", "1", 0, 406)]
        public async Task Listing_EnforcesSelectedListingBounds(bool authenticated, string authorId, string page, string count, int total, int status)
        {
            _users.Setup(service => service.GetId(null)).Returns((authenticated, 42));
            _users.Setup(service => service.IsValidId(12)).ReturnsAsync(true);
            _posts.Setup(service => service.GetCount()).ReturnsAsync(total);
            _posts.Setup(service => service.GetPublishedCount(12)).ReturnsAsync(total);
            _posts.Setup(service => service.GetCount(42)).ReturnsAsync(total);
            _posts.Setup(service => service.Read(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(new List<BlogPost>());
            _posts.Setup(service => service.Read(It.IsAny<int>(), It.IsAny<int>(), 12)).ReturnsAsync(new List<BlogPost>());
            _posts.Setup(service => service.AdminRead(It.IsAny<int>(), It.IsAny<int>(), 42)).ReturnsAsync(new List<BlogPost>());

            IActionResult result = await CreateController().Get(page, count, authorId);

            Assert.Equal(status, Assert.IsAssignableFrom<IStatusCodeActionResult>(result).StatusCode);
            if (status == 406)
            {
                _posts.Verify(service => service.Read(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
                _posts.Verify(service => service.Read(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
                _posts.Verify(service => service.AdminRead(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
            }
        }

        [Fact]
        public async Task GetById_ReturnsTypedEnvelope()
        {
            BlogPost post = new BlogPost { Id = 7, Title = "Post" };
            _posts.Setup(service => service.Read(7)).ReturnsAsync(post);

            ResponseBody<BlogPost> body = Assert.IsType<ResponseBody<BlogPost>>(
                Assert.IsType<OkObjectResult>(await CreateController().Get(7)).Value);

            Assert.Same(post, body.Data);
            Assert.Equal("7", body.Id);
            Assert.Equal("BlogPost", body.Type);
        }

        [Theory]
        [InlineData("create")]
        [InlineData("update")]
        public async Task MissingIdentity_RejectsMutation(string action)
        {
            Assert.IsType<BadRequestResult>(await Invoke(CreateController(), action, new BlogPost()));
            _posts.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Post_ReturnsCreatedEnvelopeAndLocation()
        {
            BlogPost post = new BlogPost { Id = 7, Title = "Post" };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _posts.Setup(service => service.Create(post, 42)).ReturnsAsync(post);

            CreatedResult result = Assert.IsType<CreatedResult>(await CreateController().Post(post));

            Assert.Equal("api/blogpost/7", result.Location);
            Assert.Same(post, Assert.IsType<ResponseBody<BlogPost>>(result.Value).Data);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Patch_UsesAuthenticatedOwnerAndReportsUpdateOutcome(bool found)
        {
            BlogPost post = new BlogPost { Id = 7, Title = "Changed" };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _posts.Setup(service => service.Update(post, 42)).ReturnsAsync(found ? post : null);

            IActionResult result = await CreateController().Patch(post);

            if (found)
            {
                Assert.Same(post, Assert.IsType<ResponseBody<BlogPost>>(Assert.IsType<OkObjectResult>(result).Value).Data);
            }
            else
            {
                Assert.IsType<BadRequestResult>(result);
            }
        }

        [Theory]
        [InlineData(true, 204)]
        [InlineData(false, 404)]
        public async Task Delete_ReturnsDeletionOutcome(bool deleted, int status)
        {
            _posts.Setup(service => service.Delete(7)).ReturnsAsync(deleted);
            Assert.Equal(status, Assert.IsAssignableFrom<StatusCodeResult>(await CreateController().Delete(7)).StatusCode);
        }

        [Theory]
        [InlineData("list", false)]
        [InlineData("read", false)]
        [InlineData("create", false)]
        [InlineData("update", false)]
        [InlineData("delete", false)]
        [InlineData("create", true)]
        [InlineData("update", true)]
        [InlineData("delete", true)]
        public async Task ServiceFailure_ReturnsLoggingResponse(string action, bool databaseFailure)
        {
            Exception failure = databaseFailure ? new DbUpdateException("write failed") : new InvalidOperationException("failed");
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _posts.Setup(service => service.GetCount()).ThrowsAsync(failure);
            _posts.Setup(service => service.GetCount(42)).ThrowsAsync(failure);
            _posts.Setup(service => service.Read(7)).ThrowsAsync(failure);
            _posts.Setup(service => service.Create(It.IsAny<BlogPost>(), 42)).ThrowsAsync(failure);
            _posts.Setup(service => service.Update(It.IsAny<BlogPost>(), 42)).ThrowsAsync(failure);
            _posts.Setup(service => service.Delete(7)).ThrowsAsync(failure);
            StatusCodeResult error = new StatusCodeResult(500);
            ObjectResult info = new ObjectResult("database error") { StatusCode = 500 };
            if (databaseFailure)
            {
                _logger.Setup(service => service.Info((DbUpdateException)failure)).Returns(info);
            }
            else
            {
                _logger.Setup(service => service.Error(failure)).Returns(error);
            }

            Assert.Same(databaseFailure ? (IActionResult)info : error, await Invoke(CreateController(), action, new BlogPost()));
            _logger.VerifyAll();
        }

        private static Task<IActionResult> Invoke(BlogPostController controller, string action, BlogPost post)
        {
            return action switch
            {
                "list" => controller.Get("1", "10", null),
                "read" => controller.Get(7),
                "create" => controller.Post(post),
                "update" => controller.Patch(post),
                "delete" => controller.Delete(7),
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            };
        }

        private BlogPostController CreateController()
        {
            return new BlogPostController(_posts.Object, _users.Object, _logger.Object);
        }
    }
}
