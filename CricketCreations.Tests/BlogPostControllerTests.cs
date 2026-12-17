using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class BlogPostControllerTests
    {
        private readonly Mock<IBlogPostService> _blogPostService = new Mock<IBlogPostService>(MockBehavior.Strict);
        private readonly Mock<IUserService> _userService = new Mock<IUserService>(MockBehavior.Strict);
        private readonly Mock<ILoggerService> _loggerService = new Mock<ILoggerService>(MockBehavior.Strict);

        [Fact]
        public async Task Get_MissingBlogPost_ReturnsNotFound()
        {
            _blogPostService.Setup(service => service.Read(42)).ReturnsAsync((BlogPost)null);
            BlogPostController controller = new BlogPostController(
                _blogPostService.Object, _userService.Object, _loggerService.Object);

            IActionResult result = await controller.Get(42);

            NotFoundResult notFound = Assert.IsType<NotFoundResult>(result);
            Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
            _blogPostService.Verify(service => service.Read(42), Times.Once);
            _blogPostService.VerifyNoOtherCalls();
            _userService.VerifyNoOtherCalls();
            _loggerService.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData("0", "1", false)]
        [InlineData("-1", "1", false)]
        [InlineData("1", "0", false)]
        [InlineData("1", "-1", false)]
        [InlineData("1", "1", true)]
        public async Task Get_Pagination_RejectsNonPositiveValues(string page, string count, bool expectedValid)
        {
            _blogPostService.Setup(service => service.GetCount()).ReturnsAsync(0);
            _blogPostService.Setup(service => service.Read(It.IsAny<int>(), It.IsAny<int>()))
                .ReturnsAsync(new List<BlogPost>());
            _userService.Setup(service => service.GetId(It.IsAny<ClaimsPrincipal>())).Returns((false, 0));
            BlogPostController controller = new BlogPostController(
                _blogPostService.Object, _userService.Object, _loggerService.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext(),
                },
            };

            IActionResult result = await controller.Get(page, count, null);

            if (expectedValid)
            {
                Assert.IsType<OkObjectResult>(result);
                _blogPostService.Verify(service => service.GetCount(), Times.Once);
                _blogPostService.Verify(service => service.Read(1, 1), Times.Once);
                _userService.Verify(service => service.GetId(It.IsAny<ClaimsPrincipal>()), Times.Once);
            }
            else
            {
                StatusCodeResult invalid = Assert.IsType<StatusCodeResult>(result);
                Assert.Equal(StatusCodes.Status406NotAcceptable, invalid.StatusCode);
            }

            _blogPostService.VerifyNoOtherCalls();
            _userService.VerifyNoOtherCalls();
            _loggerService.VerifyNoOtherCalls();
        }
    }
}
