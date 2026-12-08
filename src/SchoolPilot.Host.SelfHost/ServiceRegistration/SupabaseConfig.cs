using SchoolPilot.Infrastructure.Helpers.SuperbaseHelper;
using Supabase;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class SupabaseConfig
    {
        public static IServiceCollection AddSupabaseServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<Client>(sp =>
            {
                var client = new Client(
                    configuration["Supabase:Url"],
                    configuration["Supabase:Key"],
                    new SupabaseOptions
                    {
                        AutoConnectRealtime = false
                    });

                client.InitializeAsync().GetAwaiter().GetResult();
                return client;
            });

            services.AddScoped<SupabaseStorageService>();
            return services;
        }
    }
}
