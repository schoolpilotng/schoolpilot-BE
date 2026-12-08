using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using SchoolPilot.Api.Filters;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SchoolPilot.Host.SelfHost.Swagger
{
    public class AddAuthHeaderOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            operation.Security ??= new List<OpenApiSecurityRequirement>();
            if (context.GetControllerAndActionAttributes<AllowAnonymousAttribute>().Any())
            {
                return;
            }

            if (!context.GetControllerAndActionAttributes<BasicKeyAuthorizeAttribute>().Any()
                && !context.GetControllerAndActionAttributes<UserAuthorizeFilterAttribute>().Any()
                && !context.GetControllerAndActionAttributes<AutomationAuthorizationFilterAttribute>().Any()
                && !context.GetControllerAndActionAttributes<StrictClientCredentialAuthorizeFilterAttribute>().Any())
            {
                return;
            }

            if (!operation.Responses.ContainsKey("401"))
            {
                operation.Responses.Add("401", new OpenApiResponse { Description = "Unauthorized" });
            }

            if (!operation.Responses.ContainsKey("403"))
            {
                operation.Responses.Add("403", new OpenApiResponse { Description = "Forbidden" });
            }
            var scheme = new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            };
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [scheme] = new List<string>()
            });
        }
    }
}
