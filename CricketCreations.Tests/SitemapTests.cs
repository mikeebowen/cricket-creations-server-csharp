using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using AutoMapper;
using CricketCreations.Controllers;
using CricketCreations.Services;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    public class SitemapTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Sitemap_ContainsStaticAndRepositoryUrlsAsWellFormedXml(bool bodyControlFeature)
        {
            Mock<ISitemapRepository> repository = new Mock<ISitemapRepository>(MockBehavior.Strict);
            repository.Setup(repo => repo.GetSitemapUrls()).Returns(new List<SitemapUrlDTO>
            {
                new SitemapUrlDTO { Location = "/blog/7?x=1&y=2", Created = "2026-01-02" },
            });
            SitemapService service = new SitemapService(repository.Object, Mock.Of<IMapper>());
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("example.test");
            Mock<IHttpBodyControlFeature> feature = new Mock<IHttpBodyControlFeature>();
            feature.SetupProperty(value => value.AllowSynchronousIO, false);
            if (bodyControlFeature)
            {
                context.Features.Set(feature.Object);
            }

            using (MemoryStream body = new MemoryStream())
            {
                context.Response.Body = body;
                SitemapController controller = new SitemapController(service)
                {
                    ControllerContext = new ControllerContext { HttpContext = context },
                };

                controller.Index();

                XDocument xml = XDocument.Parse(Encoding.UTF8.GetString(body.ToArray()).TrimStart('\uFEFF'));
                XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
                Assert.Equal("application/xml", context.Response.ContentType);
                Assert.Equal(
                    new[] { "https://example.test", "https://example.test/projects", "https://example.test/blog", "https://example.test/blog/7?x=1&y=2" },
                    xml.Descendants(ns + "loc").Select(element => element.Value));
                Assert.Equal("2026-01-02", Assert.Single(xml.Descendants(ns + "lastmod")).Value);
                if (bodyControlFeature)
                {
                    Assert.True(feature.Object.AllowSynchronousIO);
                }
            }
        }
    }
}
