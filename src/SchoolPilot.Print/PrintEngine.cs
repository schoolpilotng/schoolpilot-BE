using Microsoft.Extensions.Hosting;
using PdfSharp;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using TheArtOfDev.HtmlRenderer.PdfSharp;
using SchoolPilot.Print.Interfaces;

namespace SchoolPilot.Print.Services
{
    public class PrintEngine : IPrintEngine
    {
        private readonly IHostEnvironment _hostEnvironment;
        private readonly string _templatesPath;

        public PrintEngine(IHostEnvironment hostEnvironment)
        {
            _hostEnvironment = hostEnvironment;
            _templatesPath = Path.Combine(AppContext.BaseDirectory, "Templates");

            if (!Directory.Exists(_templatesPath))
                Directory.CreateDirectory(_templatesPath);
        }

        public string GetTemplatePath(string templateName)
        {
            var path = Path.Combine(_templatesPath, $"{templateName}.cshtml");
            if (!File.Exists(path))
                throw new FileNotFoundException($"Template '{templateName}' not found at: {path}");
            return path;
        }

        public Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
            => ConvertHtmlToPdfAsync(htmlContent, landscape: false);

        public Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent, bool landscape)
        {
            return Task.Run(() =>
            {
                try
                {
                    var config = BuildConfig(landscape);
                    var pdf = PdfGenerator.GeneratePdf(htmlContent, config);

                    using var ms = new MemoryStream();
                    pdf.Save(ms, false);
                    return ms.ToArray();
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to convert HTML to PDF: {ex.Message}", ex);
                }
            });
        }

        public Task<byte[]> ConvertManyHtmlToSinglePdfAsync(
            IReadOnlyList<string> htmlDocuments,
            bool landscape = false)
        {
            return Task.Run(() =>
            {
                if (htmlDocuments == null || htmlDocuments.Count == 0)
                    throw new ArgumentException("No HTML documents supplied.", nameof(htmlDocuments));

                try
                {
                    var config = BuildConfig(landscape);

                    using var merged = new PdfDocument();

                    foreach (var html in htmlDocuments)
                    {
                        var single = PdfGenerator.GeneratePdf(html, config);

                        byte[] singleBytes;
                        using (var tmp = new MemoryStream())
                        {
                            single.Save(tmp, false);
                            singleBytes = tmp.ToArray();
                        }
                        single.Close();

                        using var singleStream = new MemoryStream(singleBytes);
                        using var importable = PdfReader.Open(singleStream, PdfDocumentOpenMode.Import);

                        for (int i = 0; i < importable.PageCount; i++)
                        {
                            merged.AddPage(importable.Pages[i]);
                        }
                    }

                    if (merged.PageCount == 0)
                        merged.AddPage();

                    using var output = new MemoryStream();
                    merged.Save(output, false);
                    return output.ToArray();
                }
                catch (Exception ex)
                {
                    throw new Exception($"Failed to merge HTML documents into PDF: {ex.Message}", ex);
                }
            });
        }

        private static PdfGenerateConfig BuildConfig(bool landscape)
        {
            return new PdfGenerateConfig
            {
                PageSize = PageSize.A4,
                PageOrientation = landscape
                    ? PageOrientation.Landscape
                    : PageOrientation.Portrait,
                MarginTop = 20,
                MarginBottom = 20,
                MarginLeft = 20,
                MarginRight = 20
            };
        }
    }
}