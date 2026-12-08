
using HandlebarsDotNet;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using NLog;
using NLog.Web;
using SchoolPilot.Api.Controllers;
using SchoolPilot.Api.Controllers.StandAlone;
using SchoolPilot.Common.Configuration;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Host.DIContainer.Modules;
using SchoolPilot.Infrastructure.Helpers;
using System.Reflection;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class ServiceConfiguration
    {
        public static void ConfigureServices(IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
        {
            var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

            services.AddCorsServices();
            services.AddSwaggerServices();
            services.AddAuthenticationServices(configuration);
            services.AddDatabaseServices(configuration);
            services.AddRedisServices(configuration);
            services.AddHangfireServices(configuration);
            services.AddEmailServices(configuration);
            services.AddSupabaseServices(configuration);
            services.AddFilterServices();
            services.AddInfrastructureServices();
            services.AddPrintServices();
            services.AddSignalR();

            services.AddMediatRServices();
            services.AddAutoMapperService();
            services.Load(configuration);


            services.AddControllers()
                .AddApplicationPart(Assembly.Load("SchoolPilot.Api"))
                .ConfigureApplicationPartManager(apm =>
                {
                    apm.FeatureProviders.Add(new ControllerFeatureProvider());
                });

            services.AddControllersWithViews()
                .AddApplicationPart(Assembly.Load("SchoolPilot.Api"));

            services.AddScoped<AccountController>();
            services.AddScoped<EnumController>();
            services.AddScoped<LookupController>();
            services.AddScoped<UserController>();
            services.AddScoped<AuthController>();
            services.AddScoped<SchoolSetupController>();
            services.AddScoped<SubjectController>();
            services.AddScoped<StudentController>();
            services.AddScoped<ClassController>();
            services.AddScoped<RemarkController>();
            services.AddScoped<AssetController>();
            services.AddScoped<AttendanceController>();
            services.AddScoped<BillingController>();
            services.AddScoped<ResultController>();
            services.AddScoped<FeedbackController>();
            services.AddScoped<ChatController>();
            services.AddScoped<DemoRequestsController>();
        }

        public static async Task SeedRolesAsync(ReadWriteSchoolPilotContext context)
        {
            var rolesToSeed = Enum.GetValues(typeof(UserRole))
                                  .Cast<UserRole>()
                                  .Select(role => new Data.Entities.Users.Role
                                  {
                                      Id = SequentialGuid.Create(),
                                      Name = role,
                                      NormalizedName = role.ToString().ToUpper()
                                  })
                                  .ToList();

            var existingRoles = await context.Set<Data.Entities.Users.Role>().ToListAsync();

            foreach (var role in rolesToSeed)
            {
                if (!existingRoles.Any(r => r.Name == role.Name))
                {
                    context.Add(role);
                }
            }

            await context.SaveChangesAsync();
        }

        public static async Task SeedSuperAdminsAsync(
            ReadWriteSchoolPilotContext context,
            IConfiguration configuration,
            IPasswordHasher passwordHasher,
            Logger logger)
        {
            var options = configuration
                .GetSection(SuperAdminOptions.SectionName)
                .Get<SuperAdminOptions>();

            if (options?.Accounts == null || options.Accounts.Count == 0)
            {
                logger.Warn(
                    "No SuperAdmin accounts configured under '{Section}'. Nothing to seed.",
                    SuperAdminOptions.SectionName);
                return;
            }

            logger.Info(
                "Seeding {Count} SuperAdmin account(s) from configuration.",
                options.Accounts.Count);

            var anyInserted = false;

            foreach (var superAdmin in options.Accounts)
            {
                if (string.IsNullOrWhiteSpace(superAdmin.Email) ||
                    string.IsNullOrWhiteSpace(superAdmin.Password))
                {
                    logger.Warn(
                        "Skipping malformed SuperAdmin entry (missing email or password). Email='{Email}'",
                        superAdmin.Email);
                    continue;
                }

                var superAdminId = superAdmin.Id ?? DeriveGuidFromEmail(superAdmin.Email);
                var normalizedEmail = superAdmin.Email.Trim().ToLowerInvariant();

                var existing = await context.Users
                    .FirstOrDefaultAsync(u => u.Id == superAdminId
                                           || u.Email.ToLower() == normalizedEmail);

                if (existing != null)
                {
                    logger.Debug(
                        "SuperAdmin already exists, skipping. Email={Email}, Id={Id}",
                        superAdmin.Email, existing.Id);
                    continue;
                }

                var displayName = string.IsNullOrWhiteSpace(superAdmin.Name)
                    ? "SuperAdmin"
                    : superAdmin.Name.Trim();

                string firstName;
                string lastName;

                var spaceIndex = displayName.IndexOf(' ');
                if (spaceIndex > 0)
                {
                    firstName = displayName.Substring(0, spaceIndex);
                    lastName = displayName.Substring(spaceIndex + 1).Trim();
                }
                else
                {
                    firstName = displayName;
                    lastName = "";
                }

                var inviteId = Guid.NewGuid().ToString("N").Substring(0, 20);

                var user = new User
                {
                    Id = superAdminId,
                    LoginId = SequentialGuid.Create(),
                    UserName = superAdmin.Email.Trim(),
                    Email = superAdmin.Email.Trim(),
                    Password = passwordHasher.HashPassword(superAdmin.Password),
                    FirstName = firstName,
                    LastName = lastName,
                    Role = UserRole.SuperAdmin,
                    InviteId = inviteId,
                    IsDeprecated = false,
                    CreatedOn = DateTime.UtcNow,
                };

                context.Users.Add(user);
                anyInserted = true;

                logger.Info(
                    "SuperAdmin seeded: Email={Email}, Id={Id}, Name={Name}",
                    superAdmin.Email, superAdminId, displayName);
            }

            if (anyInserted)
            {
                await context.SaveChangesAsync();
            }
        }

        private static Guid DeriveGuidFromEmail(string email)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            var bytes = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()));
            return new Guid(bytes);
        }
    }
}