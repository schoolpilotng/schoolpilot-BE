

using Microsoft.OpenApi.Models;
using SchoolPilot.Infrastructure.Queries.Accounts;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SchoolPilot.Api.Filters
{
    public class IgnoreTimeZoneSchemaFilter : ISchemaFilter
    {
        public void Apply(OpenApiSchema schema, SchemaFilterContext context)
        {
            if (context.Type == typeof(GetActivityLogs.Query))
            {
                if (schema.Properties.ContainsKey("timeZone"))
                {
                    schema.Properties.Remove("timeZone");
                }
            }
        }
    }
}
