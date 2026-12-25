using System;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CricketCreations.Middleware
{
    /// <summary>
    /// Represent the AuthenticationMiddleware class.
    /// </summary>
    public static class AuthenticationMiddleware
    {
        /// <summary>
        /// Configures JWT bearer authentication for the application.
        /// </summary>
        /// <param name="services">The service collection to add authentication to.</param>
        /// <param name="config">The application configuration.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddTokenAuthentication(this IServiceCollection services, IConfiguration config)
        {
            string secret = Environment.GetEnvironmentVariable("JWT_SECRET");

            var key = Encoding.ASCII.GetBytes(secret);
            services.AddAuthentication(x =>
            {
                x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(x =>
            {
                x.TokenValidationParameters = new TokenValidationParameters
                {
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,

                    // ValidIssuer = "localhost",
                    // ValidAudience = "localhost"
                };
                x.RequireHttpsMetadata = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")?.ToLower() == "development" ? false : true; // TODO: change this to true for
                x.SaveToken = true;
            });

            return services;
        }
    }
}
