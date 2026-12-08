using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using SchoolPilot.Common.Helpers;
using SchoolPilot.Infrastructure.Helpers;

namespace SchoolPilot.Host.DIContainer.Modules
{
    public static class SchoolPilotModule
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public static IServiceCollection Load(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<IEnumEngine>(_ => new EnumEngine());
            services.AddSingleton<IPermissionMapper>(_ => new PermissionMapper());

            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.FullName?.StartsWith("SchoolPilot") == true)
                .ToList();

            Logger.Debug("Scanning {Count} SchoolPilot assemblies for DI registration.", assemblies.Count);

            foreach (var assembly in assemblies)
            {
                try
                {
                    var types = assembly.GetTypes()
                        .Where(t => t.IsClass &&
                                   !t.IsAbstract &&
                                   !t.IsGenericTypeDefinition &&
                                   t.Namespace != null &&
                                   !t.Name.Contains("<>") &&
                                   !t.Name.Contains("Enumerator") &&
                                   !t.Name.Contains("Exception") &&
                                   !t.Name.Contains("Attribute"))
                        .Where(t => !new[]
                        {
                            typeof(EnumEngine),
                            typeof(PermissionMapper)
                        }.Contains(t))
                        .ToList();

                    foreach (var type in types)
                    {
                        try
                        {
                            if (type.Namespace.StartsWith("System") || type.Namespace.StartsWith("Microsoft"))
                                continue;

                            var interfaces = type.GetInterfaces()
                                .Where(i => i.Name == $"I{type.Name}" &&
                                           !i.IsGenericType &&
                                           !i.IsGenericTypeDefinition &&
                                           i.FullName != null &&
                                           !i.FullName.StartsWith("System.Collections") &&
                                           !i.FullName.Contains("Enumerable") &&
                                           !i.FullName.Contains("Enumerator"))
                                .ToList();

                            foreach (var interfaceType in interfaces)
                            {
                                if (type.Namespace.StartsWith("SchoolPilot") && interfaceType.FullName.StartsWith("SchoolPilot"))
                                {
                                    services.AddTransient(interfaceType, type);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Error(ex, "Could not register {Type}: {Message}", type.Name, ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Error processing assembly {Assembly}: {Message}", assembly.FullName, ex.Message);
                }
            }

            Logger.Debug("DI auto-registration complete.");

            return services;
        }
    }
}