using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.interfaces;
using CricketCreations.Interfaces;
using CricketCreations.Middleware;
using CricketCreations.Models;
using CricketCreations.Services;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CricketCreations.Tests
{
    [Collection("Process state")]
    public class InfrastructureTests : IDisposable
    {
        private readonly string _originalDirectory = Directory.GetCurrentDirectory();
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "CricketCreations.Tests-" + Guid.NewGuid());
        private readonly Dictionary<string, string> _environment = new Dictionary<string, string>();

        public InfrastructureTests()
        {
            Directory.CreateDirectory(Path.Combine(_directory, "wwwroot"));
            Directory.SetCurrentDirectory(_directory);
            SetEnvironment("JWT_SECRET", "test-only-signing-key-with-at-least-thirty-two-bytes");
            SetEnvironment("TOKEN_EXPIRATION_IN_MINUTES", "15");
            SetEnvironment("ASPNETCORE_ENVIRONMENT", "Development");
            SetEnvironment("DB_CONNECTION_STRING", "Server=localhost;Database=CoverageTests;Integrated Security=true;TrustServerCertificate=true");
            SetEnvironment("PUBLIC_SITE_ORIGIN", null);
            SetEnvironment("TRUSTED_PROXY_ADDRESSES", null);
            SetEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", null);
        }

        [Fact]
        public void Jwt_ValidatesSignatureIdentityAndExpiry()
        {
            JwtService service = new JwtService();
            UserDTO user = new UserDTO
            {
                Id = 42,
                UserName = "reader",
                Name = "Test",
                Surname = "Reader",
                Email = "reader@example.test",
                Role = UserDTO.RoleTypes.Administrator,
            };
            DateTime before = DateTime.UtcNow;

            string token = service.GenerateSecurityToken(user);

            ClaimsPrincipal principal = new JwtSecurityTokenHandler().ValidateToken(
                token,
                new TokenValidationParameters
                {
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(Environment.GetEnvironmentVariable("JWT_SECRET"))),
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                },
                out SecurityToken validated);
            Assert.Equal("42", principal.FindFirst("Id").Value);
            Assert.Equal("reader", principal.Identity.Name);
            Assert.Equal("reader@example.test", principal.FindFirst(ClaimTypes.Email).Value);
            Assert.Equal("Test", principal.FindFirst(ClaimTypes.GivenName).Value);
            Assert.Equal("Reader", principal.FindFirst(ClaimTypes.Surname).Value);
            Assert.True(principal.IsInRole("Administrator"));
            Assert.InRange(validated.ValidTo, before.AddMinutes(15).AddSeconds(-1), DateTime.UtcNow.AddMinutes(15));
            Assert.Equal(SecurityAlgorithms.HmacSha256, Assert.IsType<JwtSecurityToken>(validated).Header.Alg);
        }

        [Fact]
        public void RefreshTokens_AreIndependentBase64Values()
        {
            JwtService service = new JwtService();

            string first = service.GenerateRefreshToken();
            string second = service.GenerateRefreshToken();

            Assert.NotEqual(first, second);
            Assert.Equal(255, Convert.FromBase64String(first).Length);
            Assert.Equal(255, Convert.FromBase64String(second).Length);
        }

        [Theory]
        [InlineData("Development", false)]
        [InlineData("Production", true)]
        public void Startup_RegistersBackendAndEnvironmentSpecificAuthentication(string environment, bool requireHttps)
        {
            SetEnvironment("ASPNETCORE_ENVIRONMENT", environment);
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            Mock<Microsoft.AspNetCore.Hosting.IWebHostEnvironment> hosting = new Mock<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
            hosting.SetupGet(value => value.ContentRootPath).Returns(_directory);
            services.AddSingleton(hosting.Object);
            Startup startup = new Startup(new ConfigurationBuilder().Build());

            startup.ConfigureServices(services);

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                AuthenticationOptions authentication = provider.GetRequiredService<IOptions<AuthenticationOptions>>().Value;
                JwtBearerOptions bearer = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
                using IServiceScope scope = provider.CreateScope();
                IServiceProvider scopedProvider = scope.ServiceProvider;
                Assert.Equal(JwtBearerDefaults.AuthenticationScheme, authentication.DefaultAuthenticateScheme);
                Assert.Equal(JwtBearerDefaults.AuthenticationScheme, authentication.DefaultChallengeScheme);
                Assert.Equal(JwtBearerDefaults.AuthenticationScheme, authentication.DefaultScheme);
                Assert.Equal(requireHttps, bearer.RequireHttpsMetadata);
                Assert.True(bearer.SaveToken);
                Assert.True(bearer.TokenValidationParameters.ValidateLifetime);
                Assert.False(bearer.TokenValidationParameters.ValidateIssuer);
                Assert.False(bearer.TokenValidationParameters.ValidateAudience);
                Assert.NotNull(bearer.TokenValidationParameters.IssuerSigningKey);
                Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", scopedProvider.GetRequiredService<CricketCreationsDatabase.CricketCreationsContext>().Database.ProviderName);
                Assert.IsType<BlogPostService>(scopedProvider.GetRequiredService<IBlogPostService>());
                Assert.IsType<PageService>(scopedProvider.GetRequiredService<IPageService>());
                Assert.IsType<TagService>(scopedProvider.GetRequiredService<ITagService>());
                Assert.IsType<UserService>(scopedProvider.GetRequiredService<IUserService>());
            }

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(CricketCreationsDatabase.CricketCreationsContext)
                && descriptor.Lifetime == ServiceLifetime.Scoped);
            Type[] scopedServices =
            {
                typeof(IBlogPostRepository),
                typeof(ITagRepository),
                typeof(IUserRepository),
                typeof(IPageRepository),
                typeof(ISitemapRepository),
                typeof(IBlogPostService),
                typeof(ITagService),
                typeof(IUserService),
                typeof(IPageService),
                typeof(ISitemapService),
                typeof(IImageService),
                typeof(IJwtService),
            };
            Assert.All(scopedServices, serviceType => Assert.Contains(services, descriptor =>
                descriptor.ServiceType == serviceType && descriptor.Lifetime == ServiceLifetime.Scoped));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("https://example.test")]
        public async Task Startup_PipelineServesImagesAndApiRoutesButNotSpaFiles(string publicOrigin)
        {
            SetEnvironment("PUBLIC_SITE_ORIGIN", publicOrigin);
            if (publicOrigin != null)
            {
                SetEnvironment("TRUSTED_PROXY_ADDRESSES", "127.0.0.1");
            }

            string webRoot = Path.Combine(_directory, "wwwroot");
            string imagePath = Path.Combine(webRoot, "Images");
            Directory.CreateDirectory(imagePath);
            await File.WriteAllTextAsync(Path.Combine(webRoot, "index.html"), "backend index");
            await File.WriteAllTextAsync(Path.Combine(imagePath, "test.png"), "image");

            Mock<ISitemapService> sitemap = new Mock<ISitemapService>();
            sitemap.Setup(value => value.GetSiteMap()).Returns(new List<SitemapUrl>());
            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Development",
                ContentRootPath = _directory,
                WebRootPath = webRoot,
                ApplicationName = typeof(Startup).Assembly.GetName().Name,
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(sitemap.Object);
            builder.Services.AddSingleton(Mock.Of<IUserService>());
            builder.Services.AddSingleton(Mock.Of<ILoggerService>());
            builder.Services.AddSingleton<IImageService, ImageService>();
            PasswordResetQueue queue = new PasswordResetQueue();
            builder.Services.AddSingleton(queue);
            builder.Services.AddTokenAuthentication(builder.Configuration);
            builder.Services.AddAuthorization();
            builder.Services.AddControllers();
            await using WebApplication app = builder.Build();
            Startup.ConfigurePipeline(app, app.Environment, app.Lifetime);
            await app.StartAsync();
            using HttpClient client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            if (publicOrigin != null)
            {
                client.DefaultRequestHeaders.Host = "other.test";
                client.DefaultRequestHeaders.Add("X-Forwarded-Host", "untrusted.test");
                client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
            }

            try
            {
                foreach (string path in new[] { "/", "/blog/1", "/index.html", "/api/unknown" })
                {
                    using HttpResponseMessage response = await client.GetAsync(path);
                    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                }

                Assert.Equal("image", await client.GetStringAsync("/Images/test.png"));
                string expectedOrigin = publicOrigin ?? client.BaseAddress.ToString().TrimEnd('/');
                Assert.Contains(expectedOrigin + "/blog", await client.GetStringAsync("/sitemap.xml"));
                UserDTO user = new UserDTO { Id = 42, UserName = "reader", Email = "reader@example.test", Name = "Test", Surname = "Reader" };
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtService().GenerateSecurityToken(user));
                using MultipartFormDataContent upload = new MultipartFormDataContent();
                upload.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("image")), "file", "test.png");
                using HttpResponseMessage uploadResponse = await client.PostAsync("/api/image", upload);
                uploadResponse.EnsureSuccessStatusCode();
                Dictionary<string, string> result = await uploadResponse.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                string expectedHost = publicOrigin == null ? client.BaseAddress.Authority : "example.test";
                Assert.StartsWith("//" + expectedHost + "/Images/", result["location"]);
                using HttpResponseMessage apiResponse = await client.PostAsJsonAsync(
                    "/api/user/set-reset-code", new PasswordReset { EmailAddress = "reader@example.test" });
                Assert.Equal(HttpStatusCode.OK, apiResponse.StatusCode);
                Assert.Equal("reader@example.test", await queue.DequeueAsync(CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(5)));
            }
            finally
            {
                await app.StopAsync();
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("http://example.test")]
        [InlineData("https://example.test/path")]
        [InlineData("https://example.test?query=value")]
        [InlineData("https://user@example.test")]
        public async Task Startup_RejectsInvalidPublicOrigin(string publicOrigin)
        {
            SetEnvironment("PUBLIC_SITE_ORIGIN", publicOrigin);
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            await using WebApplication app = builder.Build();

            Assert.Throws<InvalidOperationException>(() => Startup.ConfigurePipeline(app, app.Environment, app.Lifetime));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("127.0.0.1,")]
        [InlineData("not-an-address")]
        [InlineData("0.0.0.0")]
        [InlineData("0.0.0.0/0")]
        [InlineData("::/0")]
        public async Task Startup_RejectsMissingOrInvalidProxyAddresses(string trustedProxies)
        {
            SetEnvironment("PUBLIC_SITE_ORIGIN", "https://example.test");
            SetEnvironment("TRUSTED_PROXY_ADDRESSES", trustedProxies);
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            await using WebApplication app = builder.Build();

            Assert.Throws<InvalidOperationException>(() => Startup.ConfigurePipeline(app, app.Environment, app.Lifetime));
        }

        [Fact]
        public async Task Startup_RequiresPublicOriginWithExplicitProxyTrust()
        {
            SetEnvironment("TRUSTED_PROXY_ADDRESSES", "127.0.0.1");
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            await using WebApplication app = builder.Build();

            Assert.Throws<InvalidOperationException>(() => Startup.ConfigurePipeline(app, app.Environment, app.Lifetime));
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("https://example.test", "127.0.0.1")]
        public async Task Startup_RejectsUnrestrictedForwardedHeaders(string publicOrigin, string trustedProxies)
        {
            SetEnvironment("PUBLIC_SITE_ORIGIN", publicOrigin);
            SetEnvironment("TRUSTED_PROXY_ADDRESSES", trustedProxies);
            SetEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true");
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            await using WebApplication app = builder.Build();

            Assert.Throws<InvalidOperationException>(() => Startup.ConfigurePipeline(app, app.Environment, app.Lifetime));
        }

        [Theory]
        [InlineData("https://example.test", "127.0.0.1", "https", HttpStatusCode.OK)]
        [InlineData("https://example.test", "127.0.0.0/8,::1", "https", HttpStatusCode.OK)]
        [InlineData("https://example.test", "127.0.0.1", "http,https", HttpStatusCode.OK)]
        [InlineData("https://example.test", "127.0.0.1", "https,http", HttpStatusCode.TemporaryRedirect)]
        [InlineData("https://example.test", "127.0.0.2", "https", HttpStatusCode.TemporaryRedirect)]
        [InlineData("https://example.test:8443", "127.0.0.2", "https", HttpStatusCode.TemporaryRedirect)]
        public async Task Startup_OnlyTrustsHttpsSchemeFromConfiguredImmediateProxy(string publicOrigin, string trustedProxies, string forwardedProto, HttpStatusCode expectedStatus)
        {
            SetEnvironment("PUBLIC_SITE_ORIGIN", publicOrigin);
            SetEnvironment("TRUSTED_PROXY_ADDRESSES", trustedProxies);
            Mock<ISitemapService> sitemap = new Mock<ISitemapService>();
            sitemap.Setup(value => value.GetSiteMap()).Returns(new List<SitemapUrl>());
            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Production",
                ContentRootPath = _directory,
                ApplicationName = typeof(Startup).Assembly.GetName().Name,
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            new Startup(builder.Configuration).ConfigureServices(builder.Services);
            builder.Services.AddSingleton(sitemap.Object);
            await using WebApplication app = builder.Build();
            Startup.ConfigurePipeline(app, app.Environment, app.Lifetime);
            await app.StartAsync();
            using HttpClient client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(app.Urls.Single()) };
            client.DefaultRequestHeaders.Host = "untrusted.test";
            client.DefaultRequestHeaders.Add("X-Forwarded-Host", "attacker.test");
            client.DefaultRequestHeaders.Add("X-Forwarded-Proto", forwardedProto);

            try
            {
                using HttpResponseMessage response = await client.GetAsync("/sitemap.xml?test=1");
                Assert.Equal(expectedStatus, response.StatusCode);
                if (expectedStatus == HttpStatusCode.OK)
                {
                    Assert.Contains(publicOrigin + "/blog", await response.Content.ReadAsStringAsync());
                }
                else
                {
                    Assert.Equal(publicOrigin + "/sitemap.xml?test=1", response.Headers.Location.ToString());
                }
            }
            finally
            {
                await app.StopAsync();
            }
        }

        [Theory]
        [InlineData(0, "0")]
        [InlineData(99, "0")]
        [InlineData(100, "1")]
        public async Task ImageUpload_PreservesBytesAndRollsOverFullFolder(int existingFiles, string expectedFolder)
        {
            if (existingFiles > 0)
            {
                string folder = Path.Combine(_directory, "wwwroot", "Images", "0");
                Directory.CreateDirectory(folder);
                for (int index = 0; index < existingFiles; index++)
                {
                    File.WriteAllText(Path.Combine(folder, index + ".png"), "existing");
                }
            }

            byte[] content = Encoding.UTF8.GetBytes("test image content");
            using (MemoryStream stream = new MemoryStream(content))
            {
                FormFile file = new FormFile(stream, 0, stream.Length, "image", "test image.png");
                ImageController controller = new ImageController(new ImageService());

                Dictionary<string, string> result = await controller.UploadFile(file, "example.test");

                string location = result["location"];
                Assert.StartsWith("//example.test/Images/" + expectedFolder + "/", location);
                Assert.EndsWith("-test_image.png", location);
                string savedPath = Path.Combine(_directory, "wwwroot", "Images", expectedFolder, location.Split('/').Last());
                Assert.Equal(content, await File.ReadAllBytesAsync(savedPath));
            }
        }

        public void Dispose()
        {
            Directory.SetCurrentDirectory(_originalDirectory);
            foreach (KeyValuePair<string, string> variable in _environment)
            {
                Environment.SetEnvironmentVariable(variable.Key, variable.Value);
            }

            Directory.Delete(_directory, true);
        }

        private void SetEnvironment(string name, string value)
        {
            if (!_environment.ContainsKey(name))
            {
                _environment.Add(name, Environment.GetEnvironmentVariable(name));
            }

            Environment.SetEnvironmentVariable(name, value);
        }
    }
}
