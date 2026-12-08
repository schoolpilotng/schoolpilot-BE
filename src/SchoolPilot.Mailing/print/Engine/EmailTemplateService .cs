using RazorLight;
using System.Reflection;

namespace SchoolPilot.Mailing.print.Engine
{
    public interface IEmailTemplateService
    {
        Task<string> RenderTemplateAsync<TModel>(string templateName, TModel model);
    }

    public class EmailTemplateService : IEmailTemplateService
    {
        private readonly IRazorLightEngine _engine;

        public EmailTemplateService()
        {
            var assembly = Assembly.GetAssembly(typeof(EmailTemplateService))!;
            var assemblyLocation = Path.GetDirectoryName(assembly.Location)!;
            var templateRoot = Path.Combine(assemblyLocation, "print", "Templates");

            _engine = new RazorLightEngineBuilder()
                .UseFileSystemProject(templateRoot)
                .UseMemoryCachingProvider()
                .Build();
        }

        public async Task<string> RenderTemplateAsync<TModel>(string templateName, TModel model)
        {
            var viewPath = $"{templateName}.cshtml";
            return await _engine.CompileRenderAsync(viewPath, model);
        }
    }
}