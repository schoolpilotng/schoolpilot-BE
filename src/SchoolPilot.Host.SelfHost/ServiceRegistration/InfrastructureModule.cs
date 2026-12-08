using HandlebarsDotNet;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Host.Hangfire;
using SchoolPilot.Infrastructure.Helpers;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class InfrastructureModule
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IStudentNumberGenerator, StudentNumberGeneratorHelper>();
            services.AddHttpContextAccessor();
            services.AddTransient<IMethodExecutionHelper, MethodExecutionHelper>();

            Handlebars.RegisterHelper("formatCurrency", (writer, context, arguments) =>
            {
                if (arguments[0] is decimal d) writer.WriteSafeString(d.ToString("C"));
            });

            return services;
        }
    }
}
