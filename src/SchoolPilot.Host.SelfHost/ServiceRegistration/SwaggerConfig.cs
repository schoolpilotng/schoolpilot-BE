using Asp.Versioning;
using Microsoft.Extensions.Options;
using SchoolPilot.Host.SelfHost.Swagger;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class SwaggerConfig
    {
        public static IServiceCollection AddSwaggerServices(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();

            services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ReportApiVersions = true;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
            });
            services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();

            services.AddSwaggerGen();

            return services;
        }
    }
}