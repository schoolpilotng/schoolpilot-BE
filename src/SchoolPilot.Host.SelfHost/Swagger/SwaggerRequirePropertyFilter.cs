using Microsoft.OpenApi.Models;
using SchoolPilot.Common.Attributes;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace SchoolPilot.Host.SelfHost.Swagger
{
    internal class SwaggerRequirePropertyFilter : ISchemaFilter
    {
        public void Apply(OpenApiSchema schema, SchemaFilterContext context)
        {
            var properties = context.Type.GetProperties();
            foreach (var property in properties)
            {
                var attributes = property.GetCustomAttributes();

                if(attributes.Any(a => a is RequireNonDefaultAttribute || a is RequireNotEmptyAttribute))
                {
                    var propertyNameInCamelCasing = char.ToLowerInvariant(property.Name[0]) + property.Name.Substring(1);

                    if(schema.Required == null)
                    {
                        schema.Required = new HashSet<string>
                        {
                            propertyNameInCamelCasing
                        };
                    }
                    else
                    {
                        schema.Required.Add(propertyNameInCamelCasing);
                    }
                }

            }
        }
    }
}
