using Asp.Versioning;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using SchoolPilot.Api.Filters;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SchoolPilot.Host.SelfHost.Swagger
{
    public class ConfigureSwaggerOptions : IConfigureOptions<SwaggerGenOptions>
    {
        private readonly ISwaggerDocumentProvider _swaggerDocumentProvider;
        private readonly IConfiguration _configuration;

        public ConfigureSwaggerOptions(
            ISwaggerDocumentProvider swaggerDocumentProvider,
            IConfiguration configuration)
        {
            _swaggerDocumentProvider = swaggerDocumentProvider;
            _configuration = configuration;
        }

        public void Configure(SwaggerGenOptions options)
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "SchoolPilot", Version = "v1" });
            options.SwaggerDoc("v2", new OpenApiInfo { Title = "SchoolPilot", Version = "v2" });

            options.SwaggerDoc("default", new OpenApiInfo { Title = "Default", Version = "v1" });

            foreach (var description in _swaggerDocumentProvider.DocPageToControllersMapping)
            {
                var docName = FormatKeyToDoc(description.Key);
                options.SwaggerDoc(docName, new OpenApiInfo
                {
                    Title = description.Key,
                    Version = "v1",
                    Description = "Grouped endpoints for " + description.Key
                });
            }

            options.CustomSchemaIds(type =>
            {
                if (type.IsNested && type.DeclaringType != null)
                {
                    return $"{type.DeclaringType.FullName?.Replace("+", ".")}.{type.Name}";
                }

                return type.FullName?.Replace("+", ".") ?? type.Name;
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer 12345abcdef'",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        },
                        Scheme = "oauth2",
                        Name = "Bearer",
                        In = ParameterLocation.Header
                    },
                    new List<string>()
                }
            });

            options.OperationFilter<AddAuthHeaderOperationFilter>();
            options.OperationFilter<AddRequiredHeadersFilter>();
            options.OperationFilter<ApiVersionOperationFilter>();
            options.OperationFilter<RemoveVersionFromParameterFilter>();
            options.OperationFilter<SwaggerCleanupFilter>(_configuration);
            options.OperationFilter<UpdateFileResponseTypeFilter>();

            options.DocumentFilter<ReplaceVersionWithExactValueInPathFilter>();

            options.SchemaFilter<SwaggerRequirePropertyFilter>();
            options.SchemaFilter<IgnoreTimeZoneSchemaFilter>();

            options.DescribeAllParametersInCamelCase();


            options.DocInclusionPredicate((docName, apiDesc) =>
            {
                if (apiDesc.RelativePath is null)
                    return false;

                if (docName.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                    && docName.Length > 1
                    && char.IsDigit(docName[1]))
                {
                    if (!apiDesc.ActionDescriptor.EndpointMetadata.Any())
                        return false;

                    var versionAttribute = apiDesc.ActionDescriptor.EndpointMetadata
                        .OfType<ApiVersionAttribute>()
                        .FirstOrDefault();

                    return versionAttribute?.Versions
                        .Any(v => $"v{v.ToString().Split('.')[0]}" == docName) ?? false;
                }

                if (docName != "default")
                {
                    if (_swaggerDocumentProvider.DocPageToControllersMapping
                        .TryGetValue(docName, out var routes))
                    {
                        return routes.Any(a =>
                            apiDesc.RelativePath.StartsWith(a, StringComparison.OrdinalIgnoreCase));
                    }
                    return false;
                }

                return !_swaggerDocumentProvider.MappedPrefixes
                    .Any(a => apiDesc.RelativePath.StartsWith(a, StringComparison.OrdinalIgnoreCase));
            });
        }

        /// <summary>
        /// Formats the key used in DocPageToControllersMapping to the name for the Swagger doc,
        /// so that Swagger will recognize it. Must match what <c>SwaggerConfig</c> /
        /// <c>Program.cs</c> uses for <c>UseSwaggerUI</c> endpoints.
        /// </summary>
        public static string FormatKeyToDoc(string key) => key.ToLowerInvariant();
    }
}