using System;
using System.Collections.Generic;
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
    public class PageControllerTests
    {
        private readonly Mock<IPageService> _pages = new Mock<IPageService>(MockBehavior.Strict);
        private readonly Mock<IUserService> _users = new Mock<IUserService>();
        private readonly Mock<ILoggerService> _logger = new Mock<ILoggerService>(MockBehavior.Strict);

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Get_ReturnsCollectionWithTotal(bool admin)
        {
            List<Page> pages = new List<Page> { new Page { Id = 7, Title = "About" } };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _pages.Setup(service => service.Read()).ReturnsAsync(pages);
            _pages.Setup(service => service.AdminRead(42)).ReturnsAsync(pages);
            PageController controller = CreateController();

            IActionResult result = admin ? await controller.AdminGet() : await controller.Get();

            ResponseBody<List<Page>> body = Assert.IsType<ResponseBody<List<Page>>>(
                Assert.IsType<OkObjectResult>(result).Value);
            Assert.Same(pages, body.Data);
            Assert.Equal(1, JObject.Parse(body.GetJson())["meta"]["total"]);
            _pages.Verify(service => service.AdminRead(42), admin ? Times.Once() : Times.Never());
            _pages.Verify(service => service.Read(), admin ? Times.Never() : Times.Once());
        }

        [Fact]
        public async Task GetById_ReturnsPageAndTotal()
        {
            Page page = new Page { Id = 7, Heading = "about", Title = "About", Content = "Body" };
            _pages.Setup(service => service.Read(7)).ReturnsAsync(page);
            _pages.Setup(service => service.GetCount()).ReturnsAsync(3);

            IActionResult result = await CreateController().Get(7);

            ResponseBody<Page> body = Assert.IsType<ResponseBody<Page>>(Assert.IsType<OkObjectResult>(result).Value);
            Assert.Same(page, body.Data);
            JObject json = JObject.Parse(body.GetJson());
            Assert.Equal("7", (string)json["id"]);
            Assert.Equal("Page", (string)json["type"]);
            Assert.Equal(3, (int)json["meta"]["total"]);
        }

        [Theory]
        [InlineData("admin")]
        [InlineData("create")]
        [InlineData("update")]
        public async Task MissingIdentity_RejectsWithoutCallingPersistence(string action)
        {
            IActionResult result = await Invoke(CreateController(), action, new Page());

            Assert.IsType<BadRequestResult>(result);
            _pages.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Post_PassesAuthenticatedOwnerAndReturnsLocation()
        {
            Page request = new Page { Title = "About" };
            Page saved = new Page { Id = 7, Title = request.Title };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _pages.Setup(service => service.Create(request, 42)).ReturnsAsync(saved);

            CreatedResult result = Assert.IsType<CreatedResult>(await CreateController().Post(request));

            Assert.Equal("api/page/7", result.Location);
            Assert.Same(saved, result.Value);
            _pages.Verify(service => service.Create(request, 42), Times.Once);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Patch_DistinguishesRejectedAndSuccessfulUpdate(bool found)
        {
            Page request = new Page { Id = 7, Title = "Updated" };
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _pages.Setup(service => service.Update(request, 42)).ReturnsAsync(found ? request : null);

            IActionResult result = await CreateController().Patch(request);

            if (found)
            {
                ResponseBody<Page> body = Assert.IsType<ResponseBody<Page>>(Assert.IsType<OkObjectResult>(result).Value);
                Assert.Same(request, body.Data);
                Assert.Equal("Page", body.Type);
            }
            else
            {
                Assert.IsType<BadRequestResult>(result);
            }
        }

        [Theory]
        [InlineData(true, 204)]
        [InlineData(false, 404)]
        public async Task Delete_ReturnsStatusFromDeletionOutcome(bool deleted, int status)
        {
            _pages.Setup(service => service.Delete(7)).ReturnsAsync(deleted);

            StatusCodeResult result = Assert.IsAssignableFrom<StatusCodeResult>(await CreateController().Delete(7));

            Assert.Equal(status, result.StatusCode);
        }

        [Theory]
        [InlineData("list", false)]
        [InlineData("read", false)]
        [InlineData("admin", false)]
        [InlineData("create", false)]
        [InlineData("update", false)]
        [InlineData("delete", false)]
        [InlineData("create", true)]
        [InlineData("update", true)]
        [InlineData("delete", true)]
        public async Task ServiceFailure_ReturnsLoggerResponse(string action, bool databaseFailure)
        {
            Exception failure = databaseFailure ? new DbUpdateException("write failed") : new InvalidOperationException("failed");
            IActionResult expected = new StatusCodeResult(500);
            _users.Setup(service => service.GetId(null)).Returns((true, 42));
            _pages.Setup(service => service.Read()).ThrowsAsync(failure);
            _pages.Setup(service => service.Read(7)).ThrowsAsync(failure);
            _pages.Setup(service => service.AdminRead(42)).ThrowsAsync(failure);
            _pages.Setup(service => service.Create(It.IsAny<Page>(), 42)).ThrowsAsync(failure);
            _pages.Setup(service => service.Update(It.IsAny<Page>(), 42)).ThrowsAsync(failure);
            _pages.Setup(service => service.Delete(7)).ThrowsAsync(failure);
            if (databaseFailure)
            {
                _logger.Setup(service => service.Info((DbUpdateException)failure)).Returns(new ObjectResult("database error") { StatusCode = 500 });
            }
            else
            {
                _logger.Setup(service => service.Error(failure)).Returns((StatusCodeResult)expected);
            }

            IActionResult result = await Invoke(CreateController(), action, new Page());

            if (databaseFailure)
            {
                Assert.Equal(500, Assert.IsType<ObjectResult>(result).StatusCode);
                _logger.Verify(service => service.Info((DbUpdateException)failure), Times.Once);
            }
            else
            {
                Assert.Same(expected, result);
                _logger.Verify(service => service.Error(failure), Times.Once);
            }
        }

        private static Task<IActionResult> Invoke(PageController controller, string action, Page page)
        {
            return action switch
            {
                "list" => controller.Get(),
                "read" => controller.Get(7),
                "admin" => controller.AdminGet(),
                "create" => controller.Post(page),
                "update" => controller.Patch(page),
                "delete" => controller.Delete(7),
                _ => throw new ArgumentOutOfRangeException(nameof(action)),
            };
        }

        private PageController CreateController()
        {
            return new PageController(_pages.Object, _users.Object, _logger.Object);
        }
    }
}
