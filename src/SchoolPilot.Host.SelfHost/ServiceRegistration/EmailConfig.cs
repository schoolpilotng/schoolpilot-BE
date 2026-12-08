using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.print.Engine;
using SchoolPilot.Mailing.Services;
using SchoolPilot.Mailing.SmtpProcessor;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class EmailConfig
    {
        public static IServiceCollection AddEmailServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
            services.AddSingleton<SmtpConnectionPool>();
            services.AddHostedService<SmtpHealthCheckService>();
            services.AddScoped<IEmailTemplateService, EmailTemplateService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddSingleton<IEmailQueueService, EmailQueueService>();

            return services;
        }
    }
}
