using System;
using System.IO;
using CricketCreations.interfaces;
using CricketCreations.Interfaces;
using CricketCreations.Middleware;
using CricketCreations.Services;
using CricketCreationsDatabase;
using CricketCreationsRepository.Interfaces;
using CricketCreationsRepository.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
            // string dbConnectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            // services.AddDbContext<CricketCreationsContext>(opt => opt.UseSqlServer(dbConnectionString));
            services.AddControllers();
            services.AddTokenAuthentication(Configuration);

            if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
            {
                services.AddSpaStaticFiles(configuration =>
                {
                    configuration.RootPath = "clientapp";
                });
            }
            else
            {
                services.AddSpaStaticFiles(configuration =>
                {
                    configuration.RootPath = "clientapp/dist";
                });
            }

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
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, CricketCreationsContext cricketCreationsContext)
        {
            cricketCreationsContext.Database.Migrate();

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            if (env.IsProduction())
            {
                app.UseHttpsRedirection();
            }

            app.UseDefaultFiles();
            app.UseRouting();
            app.UseSpaStaticFiles();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseStaticFiles();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapFallbackToFile("/index.html");
            });

            // WebRootPath == null workaround. - from https://github.com/aspnet/Mvc/issues/6688
            if (string.IsNullOrWhiteSpace(env.WebRootPath))
            {
                env.WebRootPath = Path.Combine(Directory.GetCurrentDirectory(), "clientapp", "dist");
            }

            app.UseSpa(spa =>
            {
                if (env.IsDevelopment())
                {
                    spa.Options.SourcePath = "clientapp";
                }
                else
                {
                    spa.Options.SourcePath = "clientapp/dist";
                }

                // if (env.IsDevelopment())
                // {
                //    spa.UseVueCli(npmScript: "serve");
                // }
            });
        }
    }
}
