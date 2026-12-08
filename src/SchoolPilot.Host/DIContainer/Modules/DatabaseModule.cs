

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Interfaces;
using SchoolPilot.Data.Postgres.Core;
using SchoolPilot.Data.Postgres.Core.Factories;
using SchoolPilot.Lookup.Data.Postgres.Core;

namespace SchoolPilot.Host.DIContainer.Modules
{
    public static class DatabaseModule
    {
        public static IServiceCollection AddDatabaseServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<ReadSchoolPilotContext, MyPostgresReadSchoolPilotContext>();

            services.AddScoped<ReadWriteSchoolPilotContext, MyPostgresReadWriteSchoolPilotContext>();

            services.AddScoped<ReadSchoolPilotLookupContext, MyPostgresReadSchoolPilotLookupContext>();

            services.AddScoped<ReadWriteSchoolPilotLookupContext, MyPostgresReadWriteSchoolPilotLookupContext>();

            services.AddScoped<IDatabaseConnectionFactory, PostgresDatabaseConnectionFactory>();

            services.AddScoped<IDatabaseConnectionFactory, PostgresDatabaseConnectionFactory>();

            services.AddDbContext<ReadWriteSchoolPilotContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("ReadWriteSchoolPilotDb")));

            services.AddScoped<SchoolPilotContext>(provider =>
                provider.GetRequiredService<ReadWriteSchoolPilotContext>());

            services.AddDbContext<ReadWriteSchoolPilotLookupContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("ReadWriteSchoolPilotLookupDb")));

            services.AddScoped<SchoolPilotLookupContext>(provider =>
                provider.GetRequiredService<ReadWriteSchoolPilotLookupContext>());

            return services;
        }
    }
}
