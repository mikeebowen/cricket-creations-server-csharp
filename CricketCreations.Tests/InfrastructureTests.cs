using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using CricketCreations.Controllers;
using CricketCreations.interfaces;
using CricketCreations.Interfaces;
using CricketCreations.Models;
using CricketCreations.Services;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SpaServices.StaticFiles;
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
                Assert.Null(scopedProvider.GetRequiredService<ISpaStaticFileProvider>().FileProvider);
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
