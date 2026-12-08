

using Swashbuckle.AspNetCore.Annotations;
using System.Net;

namespace SchoolPilot.Api.Attributes
{
    /// <summary>
    /// Attribute to document file responses in Swagger/OpenAPI.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class SwaggerFileResponseAttribute : SwaggerResponseAttribute
    {
        public string[] Produces { get; init; } = Array.Empty<string>();

        public SwaggerFileResponseAttribute(HttpStatusCode statusCode, string? description = null, Type? type = null, params string[] produces)
            : base((int)statusCode, description, type)
        {
            Produces = produces;
        }

        public SwaggerFileResponseAttribute(int statusCode, string? description = null, Type? type = null, params string[] produces)
            : base(statusCode, description, type)
        {
            Produces = produces;
        }
    }
}
