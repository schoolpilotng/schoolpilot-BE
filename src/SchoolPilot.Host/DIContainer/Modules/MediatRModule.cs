using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace SchoolPilot.Host.DIContainer.Modules
{
    public static class MediatRModule
    {
        public static IServiceCollection AddMediatRServices(this IServiceCollection services)
        {
            var assemblyNames = new[]
            {
                "SchoolPilot.Api",
                "SchoolPilot.Data",
                "SchoolPilot.Business",
                "SchoolPilot.Infrastructure"
            };

            var assemblies = new List<Assembly>();
            foreach (var name in assemblyNames)
            {
                try
                {
                    var assembly = Assembly.Load(name);
                    assemblies.Add(assembly);
                    Console.WriteLine($"Loaded assembly: {name}");
                }
                catch (FileNotFoundException)
                {
                    Console.WriteLine($"Assembly not found: {name}");
                }
            }

            services.AddMediatR(cfg => {
                cfg.RegisterServicesFromAssemblies(assemblies.ToArray());
            });

            return services;
        }
    }
}