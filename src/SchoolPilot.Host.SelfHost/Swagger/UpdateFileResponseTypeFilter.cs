using Microsoft.OpenApi.Models;
using SchoolPilot.Api.Attributes;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Net;

namespace SchoolPilot.Host.SelfHost.Swagger
{
    public class UpdateFileResponseTypeFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var attributes = context.GetControllerAndActionAttributes<SwaggerFileResponseAttribute>()
                .OrderBy(attr => attr.StatusCode).ToList();

            if(!attributes.Any())
            {
                return;
            }

            operation.Responses.Clear();

            foreach(var attr in attributes)
            {
                var statusCode = attr.StatusCode.ToString();

                var responseSchema = new OpenApiSchema
                {
                    Format = "byte",
                    Type = "file"
                };

                var response = new OpenApiResponse
                {
                    Description = attr.Description ?? InferDescriptionFrom(statusCode),
                };

                if(attr.Produces != null)
                {
                    foreach(var produce in attr.Produces)
                    {
                        response.Content[produce] = new OpenApiMediaType
                        {
                            Schema = responseSchema
                        };
                    }
                }

                operation.Responses[statusCode] = response;
            }
        }

        private static string InferDescriptionFrom(string statusCode)
        {
            return Enum.TryParse(statusCode, true, out HttpStatusCode enumValue)
                ? enumValue.ToString() : null;
        }
    }
}
