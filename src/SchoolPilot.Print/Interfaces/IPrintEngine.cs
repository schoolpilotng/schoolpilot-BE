

namespace SchoolPilot.Print.Interfaces
{
    public interface IPrintEngine
    {
        Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent);
        string GetTemplatePath(string templateName);
        Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent, bool landscape);

        Task<byte[]> ConvertManyHtmlToSinglePdfAsync(IReadOnlyList<string> htmlDocuments, bool landscape = false);
    }
}
