using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.RegularExpressions;

namespace SchoolPilot.Host.SelfHost.Swagger
{
    internal class SwaggerCleanupFilter : IOperationFilter
    {
        private const string DefaultTimeZone = "Africa/Lagos";

        private string AccountId { get; set; }

        private string LoginId { get; set; }

        public SwaggerCleanupFilter(IConfiguration appSettings)
        {
            AccountId = appSettings["Swagger.AccountId"];
            LoginId = appSettings["Swagger.LoginId"];
        }

        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            operation.Parameters ??= new List<OpenApiParameter>();

            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-Account-Id",
                Required = false,
                In = ParameterLocation.Header,
                Schema = new OpenApiSchema
                {
                    Type = "string",
                    Default = new OpenApiString(AccountId)
                },
                Description = "Account Id"
            });

            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-Time-Zone",
                Required = false,
                In = ParameterLocation.Header,
                Schema = new OpenApiSchema
                {
                    Type = "string",
                    Default = new OpenApiString(DefaultTimeZone)
                },
                Description = "Time Zone"
            });

            foreach(var param in operation.Parameters)
            {
                param.Name = Regex.Replace(param.Name, @"^\w*\.", "");
            }

            operation.Parameters = operation.Parameters.GroupBy(x => x.Name).Select(x => x.First()).ToList();

            if(context.ApiDescription.RelativePath != null)
            {
                var routeParams = Regex.Matches(context.ApiDescription.RelativePath, @"\{(\w*)\}");
                foreach (Match routeParam in routeParams)
                {
                    var parameter = operation.Parameters.FirstOrDefault(
                        x => string.Equals(x.Name, routeParam.Groups[1].Value, StringComparison.InvariantCultureIgnoreCase));

                    if(parameter != null)
                    {
                        parameter.In = ParameterLocation.Path;
                    }
                }
            }
        }
    }
}
