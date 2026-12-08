using Hangfire;
using Hangfire.PostgreSql;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class HangfireConfig
    {
        public static IServiceCollection AddHangfireServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddHangfire(config =>
            {
                config.UseSimpleAssemblyNameTypeSerializer()
                      .UseRecommendedSerializerSettings()
                      .UsePostgreSqlStorage(configuration.GetConnectionString("ReadWriteSchoolPilotDb"));
            }); 

            services.AddHangfireServer();

            services.AddScoped<Hangfire.DailyAttendanceSessionJob>();

            return services;
        }
    }
}
