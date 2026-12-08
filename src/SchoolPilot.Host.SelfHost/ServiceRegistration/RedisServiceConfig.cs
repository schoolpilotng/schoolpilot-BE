using StackExchange.Redis;
using StackExchange.Redis.Extensions.Core.Abstractions;
using StackExchange.Redis.Extensions.Core.Configuration;
using StackExchange.Redis.Extensions.System.Text.Json;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class RedisServiceConfig
    {
        public static IServiceCollection AddRedisServices(this IServiceCollection services, IConfiguration configuration)
        {
            var redisConfiguration = new RedisConfiguration()
            {
                AbortOnConnectFail = false,
                Hosts = new RedisHost[]
                {
                    new RedisHost
                    {
                        Host = configuration["Redis:Host"],
                        Port = int.Parse(configuration["Redis:Port"])
                    }
                },
                Password = configuration["Redis:Password"],
                Database = int.Parse(configuration["Redis:Database"] ?? "0"),
                ConnectTimeout = int.Parse(configuration["Redis:ConnectTimeout"] ?? "5000")
            };

            services.AddStackExchangeRedisExtensions<SystemTextJsonSerializer>(redisConfiguration);

            services.AddSingleton<IConnectionMultiplexer>(provider =>
            {
                var options = ConfigurationOptions.Parse(
                    $"{redisConfiguration.Hosts[0].Host}:{redisConfiguration.Hosts[0].Port}," +
                    $"password={redisConfiguration.Password}," +
                    $"defaultDatabase={redisConfiguration.Database}," +
                    $"connectTimeout={redisConfiguration.ConnectTimeout}," +
                    $"abortConnect={redisConfiguration.AbortOnConnectFail}"
                );
                return ConnectionMultiplexer.Connect(options);
            });

            services.AddSingleton<IRedisClient>(provider =>
            {
                return provider.GetRequiredService<IRedisClientFactory>().GetDefaultRedisClient();
            });

            return services;
        }
    }

}
