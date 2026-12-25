using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using CricketCreations.Models;
using CricketCreations.Profiles;
using CricketCreations.Services;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class ContentServiceTests
    {
        private readonly IMapper _mapper = new MapperConfiguration(
            config =>
            {
                config.AddProfile<BlogPostProfile>();
                config.AddProfile<TagProfile>();
            },
            NullLoggerFactory.Instance).CreateMapper();

        [Theory]
        [InlineData("public")]
        [InlineData("author")]
        [InlineData("admin")]
        [InlineData("tag")]
        public async Task BlogListing_PreservesContentAndNestedTags(string scope)
        {
            Mock<IBlogPostRepository> repository = new Mock<IBlogPostRepository>(MockBehavior.Strict);
            BlogPostDTO post = new BlogPostDTO
            {
                Id = 7,
                Title = "Post",
                Subtitle = "Subtitle",
                Content = "<p>Body</p>",
                Author = "Reader",
                Published = true,
                Image = "/image.png",
                Created = new DateTime(2026, 1, 1),
                LastUpdated = new DateTime(2026, 1, 2),
                Tags = new List<TagDTO> { new TagDTO { Id = 3, Name = "dotnet" } },
            };
            List<BlogPostDTO> posts = new List<BlogPostDTO> { post };
            repository.Setup(repo => repo.Read(2, 5)).ReturnsAsync(posts);
            repository.Setup(repo => repo.Read(2, 5, 42)).ReturnsAsync(posts);
            repository.Setup(repo => repo.AdminRead(2, 5, 42)).ReturnsAsync(posts);
            repository.Setup(repo => repo.ReadByTagName(2, 5, "dotnet")).ReturnsAsync(posts);
            BlogPostService service = new BlogPostService(repository.Object, _mapper);

            List<BlogPost> result = scope switch
            {
                "public" => await service.Read(2, 5),
                "author" => await service.Read(2, 5, 42),
                "admin" => await service.AdminRead(2, 5, 42),
                "tag" => await service.ReadByTagName(2, 5, "dotnet"),
                _ => throw new ArgumentOutOfRangeException(nameof(scope)),
            };

            BlogPost mapped = Assert.Single(result);
            Assert.Equal(post.Id, mapped.Id);
            Assert.Equal(post.Title, mapped.Title);
            Assert.Equal(post.Subtitle, mapped.Subtitle);
            Assert.Equal(post.Content, mapped.Content);
            Assert.Equal(post.Author, mapped.Author);
            Assert.Equal(post.Published, mapped.Published);
            Assert.Equal(post.Image, mapped.Image);
            Assert.Equal(post.Created, mapped.Created);
            Assert.Equal(post.LastUpdated, mapped.LastUpdated);
            Assert.Equal("dotnet", Assert.Single(mapped.Tags).Name);
            switch (scope)
            {
                case "public":
                    repository.Verify(repo => repo.Read(2, 5), Times.Once);
                    break;
                case "author":
                    repository.Verify(repo => repo.Read(2, 5, 42), Times.Once);
                    break;
                case "admin":
                    repository.Verify(repo => repo.AdminRead(2, 5, 42), Times.Once);
                    break;
                case "tag":
                    repository.Verify(repo => repo.ReadByTagName(2, 5, "dotnet"), Times.Once);
                    break;
            }

            repository.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task BlogWrite_MapsRequestAndPreservesOwner(bool update, bool rejected)
        {
            Mock<IBlogPostRepository> repository = new Mock<IBlogPostRepository>(MockBehavior.Strict);
            BlogPost request = new BlogPost { Id = 7, Title = "Post", Content = "Body", Tags = new List<Tag> { new Tag { Id = 3, Name = "dotnet" } } };
            BlogPostDTO saved = new BlogPostDTO { Id = 7, Title = "Saved" };
            repository.Setup(repo => repo.Create(
                It.Is<BlogPostDTO>(post => post.Id == 7 && post.Title == "Post" && post.Content == "Body" && post.Tags.Single().Name == "dotnet"),
                42))
                .ReturnsAsync(rejected ? null : saved);
            repository.Setup(repo => repo.Update(
                It.Is<BlogPostDTO>(post => post.Id == 7 && post.Title == "Post" && post.Tags.Single().Id == 3),
                42))
                .ReturnsAsync(rejected ? null : saved);
            BlogPostService service = new BlogPostService(repository.Object, _mapper);

            BlogPost result = update ? await service.Update(request, 42) : await service.Create(request, 42);

            if (rejected)
            {
                Assert.Null(result);
            }
            else
            {
                Assert.Equal(saved.Id, result.Id);
                Assert.Equal(saved.Title, result.Title);
            }

            Assert.Single(repository.Invocations);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task BlogReadAndDelete_PreserveMissingRecordAndOutcome(bool exists)
        {
            Mock<IBlogPostRepository> repository = new Mock<IBlogPostRepository>(MockBehavior.Strict);
            repository.Setup(repo => repo.Read(7)).ReturnsAsync(exists ? new BlogPostDTO { Id = 7, Title = "Post" } : null);
            repository.Setup(repo => repo.Delete(7)).ReturnsAsync(exists);
            repository.Setup(repo => repo.GetCount()).ReturnsAsync(8);
            repository.Setup(repo => repo.GetCount(42)).ReturnsAsync(2);
            repository.Setup(repo => repo.GetPublishedCount(42)).ReturnsAsync(1);
            BlogPostService service = new BlogPostService(repository.Object, _mapper);

            BlogPost result = await service.Read(7);

            Assert.Equal(exists, result != null);
            Assert.Equal(exists, await service.Delete(7));
            Assert.Equal(8, await service.GetCount());
            Assert.Equal(2, await service.GetCount(42));
            Assert.Equal(1, await service.GetPublishedCount(42));
            repository.VerifyAll();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task PageListing_MapsPublicationStateAndContent(bool admin)
        {
            Mock<IPageRepository> repository = new Mock<IPageRepository>(MockBehavior.Strict);
            PageDTO page = new PageDTO
            {
                Id = 7,
                Heading = "about",
                Title = "About",
                Content = "<p>Body</p>",
                Published = !admin,
                Deleted = false,
                Created = new DateTime(2026, 1, 1),
                LastUpdated = new DateTime(2026, 1, 2),
            };
            repository.Setup(repo => repo.Read()).ReturnsAsync(new List<PageDTO> { page });
            repository.Setup(repo => repo.AdminRead(42)).ReturnsAsync(new List<PageDTO> { page });
            PageService service = new PageService(repository.Object);

            Page result = Assert.Single(admin ? await service.AdminRead(42) : await service.Read());

            Assert.Equal(page.Id, result.Id);
            Assert.Equal(page.Heading, result.Heading);
            Assert.Equal(page.Title, result.Title);
            Assert.Equal(page.Content, result.Content);
            Assert.Equal(page.Published, result.Published);
            Assert.Equal(page.Deleted, result.Deleted);
            Assert.Equal(page.Created, result.Created);
            Assert.Equal(page.LastUpdated, result.LastUpdated);
            Assert.Single(repository.Invocations);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task PageWrite_MapsRequestAndPreservesOwner(bool update, bool rejected)
        {
            Mock<IPageRepository> repository = new Mock<IPageRepository>(MockBehavior.Strict);
            Page request = new Page { Id = 7, Heading = "about", Title = "About", Content = "Body" };
            PageDTO saved = new PageDTO { Id = 7, Title = "Saved" };
            repository.Setup(repo => repo.Create(
                It.Is<PageDTO>(page => page.Id == 7 && page.Heading == "about" && page.Title == "About" && page.Content == "Body"),
                42))
                .ReturnsAsync(rejected ? null : saved);
            repository.Setup(repo => repo.Update(
                It.Is<PageDTO>(page => page.Id == 7 && page.Heading == "about" && page.Title == "About" && page.Content == "Body"),
                42))
                .ReturnsAsync(rejected ? null : saved);
            PageService service = new PageService(repository.Object);

            Page result = update ? await service.Update(request, 42) : await service.Create(request, 42);

            Assert.Equal(rejected, result == null);
            if (!rejected)
            {
                Assert.Equal(saved.Title, result.Title);
            }

            Assert.Single(repository.Invocations);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task PageReadAndDelete_PreserveMissingRecordAndOutcome(bool exists)
        {
            Mock<IPageRepository> repository = new Mock<IPageRepository>(MockBehavior.Strict);
            repository.Setup(repo => repo.Read(7)).ReturnsAsync(exists ? new PageDTO { Id = 7, Title = "About" } : null);
            repository.Setup(repo => repo.Delete(7)).ReturnsAsync(exists);
            repository.Setup(repo => repo.GetCount()).ReturnsAsync(3);
            PageService service = new PageService(repository.Object);

            Assert.Equal(exists, await service.Read(7) != null);
            Assert.Equal(exists, await service.Delete(7));
            Assert.Equal(3, await service.GetCount());
            repository.VerifyAll();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TagListing_MapsTagsAndRelatedPosts(bool byUser)
        {
            Mock<ITagRepository> repository = new Mock<ITagRepository>(MockBehavior.Strict);
            TagDTO tag = new TagDTO
            {
                Id = 3,
                Name = "dotnet",
                Created = new DateTime(2026, 1, 1),
                LastUpdated = new DateTime(2026, 1, 2),
                BlogPosts = new List<BlogPostDTO> { new BlogPostDTO { Id = 7, Title = "Post" } },
            };
            repository.Setup(repo => repo.Read(2, 5)).ReturnsAsync(new List<TagDTO> { tag });
            repository.Setup(repo => repo.Read(2, 5, 42)).ReturnsAsync(new List<TagDTO> { tag });
            TagService service = new TagService(repository.Object, _mapper);

            Tag result = Assert.Single(byUser ? await service.Read(2, 5, 42) : await service.Read(2, 5));

            Assert.Equal(tag.Id, result.Id);
            Assert.Equal(tag.Name, result.Name);
            Assert.Equal(tag.Created, result.Created);
            Assert.Equal(tag.LastUpdated, result.LastUpdated);
            Assert.Equal("Post", Assert.Single(result.BlogPosts).Title);
            Assert.Single(repository.Invocations);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task TagWrite_PreservesAssociationAndOwner(bool update, bool rejected)
        {
            Mock<ITagRepository> repository = new Mock<ITagRepository>(MockBehavior.Strict);
            Tag request = new Tag { Id = 3, Name = "dotnet", BlogPosts = new List<BlogPost> { new BlogPost { Id = 7 } } };
            TagDTO saved = new TagDTO { Id = 3, Name = "saved" };
            repository.Setup(repo => repo.Create(
                It.Is<TagDTO>(tag => tag.Id == 3 && tag.Name == "dotnet" && tag.BlogPosts.Single().Id == 7),
                7,
                42))
                .ReturnsAsync(rejected ? null : saved);
            repository.Setup(repo => repo.Update(
                It.Is<TagDTO>(tag => tag.Id == 3 && tag.Name == "dotnet" && tag.BlogPosts.Single().Id == 7),
                42))
                .ReturnsAsync(rejected ? null : saved);
            TagService service = new TagService(repository.Object, _mapper);

            Tag result = update ? await service.Update(request, 42) : await service.Create(request, 7, 42);

            Assert.Equal(rejected, result == null);
            if (!rejected)
            {
                Assert.Equal(saved.Name, result.Name);
            }

            Assert.Equal(
                update ? nameof(ITagRepository.Update) : nameof(ITagRepository.Create),
                Assert.Single(repository.Invocations).Method.Name);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task TagReadAndDelete_PreserveMissingRecordAndCounts(bool exists)
        {
            Mock<ITagRepository> repository = new Mock<ITagRepository>(MockBehavior.Strict);
            repository.Setup(repo => repo.Read(3)).ReturnsAsync(exists ? new TagDTO { Id = 3, Name = "dotnet" } : null);
            repository.Setup(repo => repo.Delete(3)).ReturnsAsync(exists);
            repository.Setup(repo => repo.GetCount()).ReturnsAsync(8);
            repository.Setup(repo => repo.GetCount(42)).ReturnsAsync(2);
            repository.Setup(repo => repo.GetCountOfBlogPosts("dotnet")).ReturnsAsync(4);
            TagService service = new TagService(repository.Object, _mapper);

            Assert.Equal(exists, await service.Read(3) != null);
            Assert.Equal(exists, await service.Delete(3));
            Assert.Equal(8, await service.GetCount());
            Assert.Equal(2, await service.GetCount(42));
            Assert.Equal(4, await service.GetCountOfBlogPosts("dotnet"));
            repository.VerifyAll();
        }
    }
}
