using Hangfire;
using SchoolPilot.Api.Filters;
using SchoolPilot.Host.Hangfire;
using SchoolPilot.Infrastructure.Hubs;

namespace SchoolPilot.Host.SelfHost.ServiceRegistration
{
    public static class PipelineConfiguration
    {
        public static void ConfigurePipeline(WebApplication app)
        {
            if (app.Environment.IsProduction())
            {
                app.UseMiddleware<MetaDataHelperMiddleware>();
            }

            app.UseStaticFiles();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SchoolPilot v1");
                    c.SwaggerEndpoint("/swagger/v2/swagger.json", "SchoolPilot v2");
                });
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseCors("AllowFrontend");

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseHangfireDashboard("/hangfire", new DashboardOptions
            {
                Authorization = new[] { new HangfireDashboardAuthorizationFilter() }
            });

            app.MapRazorPages();
            app.MapControllers();
            app.MapHub<ChatHub>("/hubs/chat");
        }
    }
}