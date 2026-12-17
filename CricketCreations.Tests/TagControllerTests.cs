using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CricketCreations.Tests
{
    public class TagControllerTests
    {
        private readonly Mock<ITagService> _tags = new Mock<ITagService>(MockBehavior.Strict);
        private readonly Mock<IBlogPostService> _posts = new Mock<IBlogPostService>(MockBehavior.Strict);
        private readonly Mock<IUserService> _users = new Mock<IUserService>();
        private readonly Mock<ILoggerService> _logger = new Mock<ILoggerService>(MockBehavior.Strict);

        [Theory]
        [InlineData(null, false)]
        [InlineData("42", false)]
        [InlineData(null, true)]
        public async Task Listing_ReturnsTagsAndTotal(string userId, bool empty)
        {
            List<Tag> tags = empty ? new List<Tag>() : new List<Tag> { new Tag { Id = 7, Name = "dotnet" } };
            _tags.Setup(service => service.GetCount()).ReturnsAsync(tags.Count);
            _tags.Setup(service => service.GetCount(42)).ReturnsAsync(tags.Count);
            _tags.Setup(service => service.Read(1, 1)).ReturnsAsync(tags);
            _tags.Setup(service => service.Read(1, 1, 42)).ReturnsAsync(tags);
            _users.Setup(service => service.IsValidId(42)).ReturnsAsync(true);

            ResponseBody<List<Tag>> body = Assert.IsType<ResponseBody<List<Tag>>>(
                Assert.IsType<OkObjectResult>(await CreateController().Get("1", "1", userId)).Value);

            Assert.Equal(tags, body.Data);
            Assert.Equal(tags.Count, (int)JObject.Parse(body.GetJson())["meta"]["total"]);
            _tags.Verify(service => service.Read(1, 1, 42), userId == null ? Times.Never() : Times.Once());
            _tags.Verify(service => service.Read(1, 1), userId == null ? Times.Once() : Times.Never());
        }

        [Theory]
        [InlineData(null, "1", null)]
        [InlineData("bad", "1", null)]
        [InlineData("1", null, null)]
        [InlineData("2", "1", null)]
        [InlineData("1", "1", "bad")]
        [InlineData("1", "1", "42")]
        public async Task Listing_RejectsInvalidQuery(string page, string count, string userId)
        {
            _tags.Setup(service => service.GetCount()).ReturnsAsync(1);
            _tags.Setup(service => service.GetCount(42)).ReturnsAsync(1);
            _users.Setup(service => service.IsValidId(42)).ReturnsAsync(false);

            Assert.Equal(406, Assert.IsType<StatusCodeResult>(await CreateController().Get(page, count, userId)).StatusCode);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetBlogPosts_ReturnsMatchingPostsWithTotal(bool empty)
        {
            List<BlogPost> posts = empty ? new List<BlogPost>() : new List<BlogPost> { new BlogPost { Id = 7 } };
            _tags.Setup(service => service.GetCountOfBlogPosts("dotnet")).ReturnsAsync(posts.Count);
            _posts.Setup(service => service.ReadByTagName(1, 1, "dotnet")).ReturnsAsync(posts);

            ResponseBody<List<BlogPost>> body = Assert.IsType<ResponseBody<List<BlogPost>>>(
                Assert.IsType<OkObjectResult>(await CreateController().GetBlogPosts("1", "1", "dotnet")).Value);

            Assert.Equal(posts, body.Data);
            Assert.Equal(posts.Count, (int)JObject.Parse(body.GetJson())["meta"]["total"]);
        }

        [Theory]
        [InlineData("1", "1", null)]
        [InlineData("bad", "1", "dotnet")]
        [InlineData("2", "1", "dotnet")]
        public async Task GetBlogPosts_RejectsIncompleteOrOutOfRangeQuery(string page, string count, string name)
        {
            _tags.Setup(service => service.GetCount()).ReturnsAsync(1);
            _tags.Setup(service => service.GetCountOfBlogPosts("dotnet")).ReturnsAsync(1);

            Assert.Equal(406, Assert.IsType<StatusCodeResult>(await CreateController().GetBlogPosts(page, count, name)).StatusCode);
            _posts.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task GetById_ReturnsTagEnvelope()
        {
            Tag tag = new Tag { Id = 7, Name = "dotnet" };
            _tags.Setup(service => service.Read(7)).ReturnsAsync(tag);

            ResponseBody<Tag> body = Assert.IsType<ResponseBody<Tag>>(Assert.IsType<OkObjectResult>(await CreateController().Get(7)).Value);

            Assert.Same(tag, body.Data);
            Assert.Equal("Tag", body.Type);
        }

        [Theory]
        [InlineData("create")]
        [InlineData("update")]
        public async Task MissingIdentity_RejectsMutation(string action)
        {
            Assert.IsType<BadRequestResult>(await Invoke(CreateController(), action));
            _tags.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Post_UsesAuthenticatedIdInsteadOfPayloadUserId()
        {
            Tag tag = new Tag { Id = 7, Name = "dotnet" };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _tags.Setup(service => service.Create(It.Is<Tag>(value => value.Name == "dotnet"), 7, 42)).ReturnsAsync(tag);

            CreatedResult result = Assert.IsType<CreatedResult>(await Invoke(CreateController(), "create"));

            Assert.Equal("api/tag/7", result.Location);
            Assert.Same(tag, result.Value);
            _tags.VerifyAll();
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Patch_ReportsUpdateOutcome(bool found)
        {
            Tag tag = new Tag { Id = 7, Name = "dotnet" };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _tags.Setup(service => service.Update(tag, 42)).ReturnsAsync(found ? tag : null);

            IActionResult result = await CreateController().Patch(tag);

            if (found)
            {
                Assert.Same(tag, Assert.IsType<ResponseBody<Tag>>(Assert.IsType<OkObjectResult>(result).Value).Data);
            }
            else
            {
                Assert.IsType<BadRequestResult>(result);
            }
        }

        [Theory]
        [InlineData(true, 204)]
        [InlineData(false, 404)]
        public async Task Delete_ReportsDeletionOutcome(bool deleted, int status)
        {
            _tags.Setup(service => service.Delete(7)).ReturnsAsync(deleted);
            Assert.Equal(status, Assert.IsAssignableFrom<StatusCodeResult>(await CreateController().Delete(7)).StatusCode);
        }

        [Theory]
        [InlineData("list", false)]
        [InlineData("posts", false)]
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
            _tags.Setup(service => service.GetCount()).ThrowsAsync(failure);
            _tags.Setup(service => service.GetCountOfBlogPosts("dotnet")).ThrowsAsync(failure);
            _tags.Setup(service => service.Read(7)).ThrowsAsync(failure);
            _tags.Setup(service => service.Create(It.IsAny<Tag>(), 7, 42)).ThrowsAsync(failure);
            _tags.Setup(service => service.Update(It.IsAny<Tag>(), 42)).ThrowsAsync(failure);
            _tags.Setup(service => service.Delete(7)).ThrowsAsync(failure);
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

            Assert.Same(databaseFailure ? (IActionResult)info : error, await Invoke(CreateController(), action));
            _logger.VerifyAll();
        }

        [Theory]
        [InlineData(0, 0, 2)]
        [InlineData(42, 0, 1)]
        [InlineData(0, 7, 1)]
        [InlineData(42, 7, 0)]
        public void TagData_RequiresUserAndBlogPostIds(int userId, int postId, int expectedErrors)
        {
            TagController.TagData data = new TagController.TagData { Name = "dotnet", UserId = userId, BlogPostId = postId };

            List<ValidationResult> errors = data.Validate(new ValidationContext(data)).ToList();

            Assert.Equal(expectedErrors, errors.Count);
            Assert.Equal(userId == 0, errors.Any(error => error.ErrorMessage == "The UserId field is required"));
            Assert.Equal(postId == 0, errors.Any(error => error.ErrorMessage == "The BlogPostId field is required"));
        }

        private static Task<IActionResult> Invoke(TagController controller, string action)
        {
            return action switch
            {
                "list" => controller.Get("1", "1", null),
                "posts" => controller.GetBlogPosts("1", "1", "dotnet"),
                "read" => controller.Get(7),
                "create" => controller.Post(new TagController.TagData { Name = "dotnet", BlogPostId = 7, UserId = 999 }),
                "update" => controller.Patch(new Tag { Id = 7 }),
                "delete" => controller.Delete(7),
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            };
        }

        private TagController CreateController()
        {
            return new TagController(_tags.Object, _users.Object, _logger.Object, _posts.Object);
        }
    }
}
