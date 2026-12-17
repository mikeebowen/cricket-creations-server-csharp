using System;
using System.ComponentModel.DataAnnotations;
using CricketCreations.Models;
using CricketCreationsRepository.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CricketCreations.Tests
{
    public class ModelContractTests
    {
        [Theory]
        [InlineData("new", true)]
        [InlineData("new", false)]
        [InlineData("7", true)]
        [InlineData("7", false)]
        public void PageHeadingValidation_UsesCreateOrUpdateUniquenessCheck(string id, bool unique)
        {
            Mock<IPageRepository> repository = new Mock<IPageRepository>(MockBehavior.Strict);
            repository.Setup(repo => repo.IsUniquePageHeading("about")).Returns(unique);
            repository.Setup(repo => repo.IsUniquePageHeading("about", 7)).Returns(unique);
            using (ServiceProvider provider = new ServiceCollection().AddSingleton(repository.Object).BuildServiceProvider())
            {
                ValidationContext context = new ValidationContext(new { Id = id }, provider, null);

                ValidationResult result = new IsUniquePageHeading().GetValidationResult("about", context);

                Assert.Equal(unique, result == ValidationResult.Success);
                if (!unique)
                {
                    Assert.Equal("Page heading must be unique.", result.ErrorMessage);
                }
            }

            repository.Verify(repo => repo.IsUniquePageHeading("about", 7), id == "7" ? Times.Once() : Times.Never());
            repository.Verify(repo => repo.IsUniquePageHeading("about"), id == "new" ? Times.Once() : Times.Never());
        }

        [Fact]
        public void ResponseEnvelope_SerializesCamelCaseDataAndOmitsNullErrors()
        {
            ResponseBody<BlogPost> response = new ResponseBody<BlogPost>(
                new BlogPost { Id = 7, Title = "Post" }, "BlogPost", 4);

            JObject json = JObject.Parse(response.GetJson());

            Assert.Equal("7", (string)json["id"]);
            Assert.Equal("BlogPost", (string)json["type"]);
            Assert.Equal("Post", (string)json["data"]["title"]);
            Assert.Equal(4, (int)json["meta"]["total"]);
            Assert.Null(json["errors"]);
        }

        [Fact]
        public void ErrorEnvelope_PreservesValidationDetailsAndFallbackType()
        {
            ErrorObject error = new ErrorObject { Property = "title", Message = "Required" };
            ResponseBody<ErrorObject[]> response = new ResponseBody<ErrorObject[]>(Array.Empty<ErrorObject>(), null, null)
            {
                Errors = new[] { error },
            };

            JObject json = JObject.Parse(response.GetJson());

            Assert.Equal(typeof(ErrorObject[]).ToString(), (string)json["type"]);
            Assert.Null(json["id"]);
            Assert.Equal("title", (string)json["errors"][0]["property"]);
            Assert.Equal("Required", (string)json["errors"][0]["message"]);
        }
    }
}
