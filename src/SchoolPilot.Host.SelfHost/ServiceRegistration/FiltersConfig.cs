using SchoolPilot.Api.Filters;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class FiltersConfig
    {
        public static IServiceCollection AddFilterServices(this IServiceCollection services)
        {
            services.AddScoped<UserAuthorizeFilterAttribute>();
            services.AddScoped<AccountScopeFilterAttribute>();
            services.AddScoped<TimeZoneFilterAttribute>();

            return services;
        }
    }
}
