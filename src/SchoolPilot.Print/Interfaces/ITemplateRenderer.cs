

namespace SchoolPilot.Print.Interfaces
{
    public interface ITemplateRenderer
    {
        Task<string> RenderTemplateAsync<T>(string templateName, T model) where T : class;
        Task<string> RenderTemplateWithLayoutAsync<T>(string templateName, T model) where T : class;
    }
}
