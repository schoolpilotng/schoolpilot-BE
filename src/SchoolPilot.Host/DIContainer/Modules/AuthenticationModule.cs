using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using NLog;
using System.Text;

namespace SchoolPilot.Host.DIContainer.Modules
{
    public static class AuthenticationModule
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public static IServiceCollection AddAuthenticationServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JwtSettings:Key"])),
                    ValidateIssuer = true,
                    ValidIssuer = configuration["JwtSettings:ValidIssuer"],
                    ValidateAudience = true,
                    ValidAudience = configuration["JwtSettings:ValidAudience"],
                    ValidateLifetime = true,
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        Logger.Warn(context.Exception,
                            "JWT authentication failed for {Path}. Reason: {Reason}",
                            context.Request.Path,
                            context.Exception.Message);
                        return Task.CompletedTask;
                    },

                    OnTokenValidated = context => Task.CompletedTask,

                    OnMessageReceived = context =>
                    {
                        var path = context.HttpContext.Request.Path;
                        if (path.StartsWithSegments("/hubs/chat"))
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken))
                            {
                                context.Token = accessToken;
                                return Task.CompletedTask;
                            }
                        }

                        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
                        if (string.IsNullOrEmpty(authHeader))
                        {
                            Logger.Debug(
                                "No Authorization header present on request to {Path}.",
                                context.Request.Path);
                        }
                        else if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                        {
                            Logger.Warn(
                                "Authorization header on {Path} is not a Bearer token.",
                                context.Request.Path);
                        }

                        return Task.CompletedTask;
                    }
                };
            });

            services.AddAuthorization();
            return services;
        }
    }
}