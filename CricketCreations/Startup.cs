using System;
using System.IO;
using System.Net;
using CricketCreations.interfaces;
using CricketCreations.Interfaces;
using CricketCreations.Middleware;
using CricketCreations.Services;
using CricketCreationsDatabase;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using RockLib.Logging;
using RockLib.Logging.DependencyInjection;

namespace CricketCreations
{
    /// <summary>
    /// Represent the Startup class.
    /// </summary>
    public class Startup
    {
        /// <summary>
        /// Initialize a new instance of the Startup class.
        /// </summary>
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        /// <summary>
        /// Gets or sets Configuration.
        /// </summary>
        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.

        /// <summary>
        /// Registers application services and dependencies.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        public void ConfigureServices(IServiceCollection services)
        {
            Uri publicUri = GetPublicSiteOrigin();
            if (publicUri != null)
            {
                services.AddHttpsRedirection(options => options.HttpsPort = publicUri.Port);
            }

            // string dbConnectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            // services.AddDbContext<CricketCreationsContext>(opt => opt.UseSqlServer(dbConnectionString));
            services.AddControllers();
            services.AddTokenAuthentication(Configuration);

            services.AddAutoMapper(_ => { }, typeof(Startup).Assembly);
            services.AddScoped<IBlogPostRepository, BlogPostRepository>();
            services.AddScoped<ITagRepository, TagRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IPageRepository, PageRepository>();
            services.AddScoped<ISitemapRepository, SitemapRepository>();
            services.AddScoped<IBlogPostService, BlogPostService>();
            services.AddScoped<ITagService, TagService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IPageService, PageService>();
            services.AddScoped<IImageService, ImageService>();
            services.AddScoped<ISitemapService, SitemapService>();
            services.AddSingleton<PasswordResetQueue>();
            services.AddHostedService<PasswordResetWorker>();

            string dir = Path.Join(Directory.GetCurrentDirectory(), "logs");
            Directory.CreateDirectory(dir);
            services.AddLogger().AddRollingFileLogProvider(opt =>
            {
                opt.File = Path.Join(dir, $"log.txt");
                opt.Level = LogLevel.Info;
                opt.Timeout = TimeSpan.FromSeconds(1);
                opt.MaxFileSizeKilobytes = 2048;
                opt.RolloverPeriod = RolloverPeriod.Daily;
            });

            services.AddSingleton<ILoggerService, LoggingService>();

            string connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            services.AddDbContext<CricketCreationsContext>(x => x.UseSqlServer(connectionString));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.

        /// <summary>
        /// Configures the HTTP request pipeline.
        /// </summary>
        /// <param name="app">The application builder.</param>
        /// <param name="env">The hosting environment.</param>
        /// <param name="cricketCreationsContext">The database context used during startup.</param>
        /// <param name="lifetime">The application lifetime used to release the image file provider.</param>
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, CricketCreationsContext cricketCreationsContext, IHostApplicationLifetime lifetime)
        {
            ConfigurePipeline(app, env, lifetime);
            cricketCreationsContext.Database.Migrate();
        }

        internal static void ConfigurePipeline(IApplicationBuilder app, IWebHostEnvironment env, IHostApplicationLifetime lifetime)
        {
            Uri publicUri = GetPublicSiteOrigin();
            string trustedProxies = Environment.GetEnvironmentVariable("TRUSTED_PROXY_ADDRESSES");
            if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED"), "true", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("ASPNETCORE_FORWARDEDHEADERS_ENABLED must not be enabled; configure trusted proxy addresses explicitly.");
            }

            if (publicUri != null && trustedProxies == null)
            {
                throw new InvalidOperationException("TRUSTED_PROXY_ADDRESSES is required when PUBLIC_SITE_ORIGIN is set.");
            }

            if (publicUri == null && trustedProxies != null)
            {
                throw new InvalidOperationException("PUBLIC_SITE_ORIGIN is required when TRUSTED_PROXY_ADDRESSES is set.");
            }

            if (trustedProxies != null)
            {
                ForwardedHeadersOptions options = new ForwardedHeadersOptions
                {
                    ForwardedHeaders = ForwardedHeaders.XForwardedProto,
                    ForwardLimit = 1,
                };
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();
                foreach (string entry in trustedProxies.Split(',', StringSplitOptions.TrimEntries))
                {
                    if (IPAddress.TryParse(entry, out IPAddress address) && !address.Equals(IPAddress.Any) && !address.Equals(IPAddress.IPv6Any))
                    {
                        options.KnownProxies.Add(address);
                    }
                    else if (System.Net.IPNetwork.TryParse(entry, out System.Net.IPNetwork network) && network.PrefixLength > 0)
                    {
                        options.KnownIPNetworks.Add(network);
                    }
                    else
                    {
                        throw new InvalidOperationException("TRUSTED_PROXY_ADDRESSES must contain explicit IP addresses or nonzero-prefix CIDR networks.");
                    }
                }

                app.UseForwardedHeaders(options);
            }

            if (publicUri != null)
            {
                app.Use((context, next) =>
                {
                    context.Request.Host = HostString.FromUriComponent(publicUri.Authority);
                    return next();
                });
            }

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            if (env.IsProduction())
            {
                app.UseHttpsRedirection();
            }

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            string imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images");
            Directory.CreateDirectory(imagePath);
            PhysicalFileProvider imageFiles = new PhysicalFileProvider(imagePath);
            lifetime.ApplicationStopped.Register(imageFiles.Dispose);
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = imageFiles,
                RequestPath = "/Images",
            });

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }

        private static Uri GetPublicSiteOrigin()
        {
            string publicSiteOrigin = Environment.GetEnvironmentVariable("PUBLIC_SITE_ORIGIN");
            if (publicSiteOrigin == null)
            {
                return null;
            }

            if (!Uri.TryCreate(publicSiteOrigin, UriKind.Absolute, out Uri publicUri)
                || publicUri.Scheme != Uri.UriSchemeHttps
                || publicUri.AbsolutePath != "/"
                || publicUri.UserInfo.Length != 0
                || publicUri.Query.Length != 0
                || publicUri.Fragment.Length != 0)
            {
                throw new InvalidOperationException("PUBLIC_SITE_ORIGIN must be an HTTPS origin without a path, user info, query, or fragment.");
            }

            return publicUri;
        }
    }
}
