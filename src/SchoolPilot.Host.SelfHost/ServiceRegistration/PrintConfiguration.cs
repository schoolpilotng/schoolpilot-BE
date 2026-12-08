using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SchoolPilot.Print.Interfaces;
using SchoolPilot.Print.Services;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class PrintConfiguration
    {
        public static IServiceCollection AddPrintServices(this IServiceCollection services)
        {
            services.AddRazorPages(options =>
            {
                options.RootDirectory = "/Templates";
            });

            services.AddMvc().AddRazorRuntimeCompilation()
                .AddRazorPagesOptions(options =>
                {
                    options.RootDirectory = "/Templates";
                })
                .AddViewOptions(options =>
                {
                    options.HtmlHelperOptions.ClientValidationEnabled = false;
                });

            services.Configure<RazorViewEngineOptions>(options =>
            {
                options.ViewLocationFormats.Clear();
                options.ViewLocationFormats.Add("/Templates/{0}.cshtml");
                options.ViewLocationFormats.Add("/Templates/Shared/{0}.cshtml");
                options.ViewLocationFormats.Add("/Views/Print/{0}.cshtml");
                options.ViewLocationFormats.Add("/Views/Shared/{0}.cshtml");
                options.ViewLocationFormats.Add("~/Templates/{0}.cshtml");
                options.ViewLocationFormats.Add("~/Templates/Shared/{0}.cshtml");
            });

            services.AddSingleton<ITempDataProvider, SessionStateTempDataProvider>();
            services.AddHttpContextAccessor();

            services.AddScoped<IPrintService, PrintService>();
            services.AddScoped<IPrintEngine, PrintEngine>();

            return services;
        }
    }
}