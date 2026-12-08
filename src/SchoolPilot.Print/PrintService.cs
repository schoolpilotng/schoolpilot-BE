using Microsoft.Extensions.Hosting;
using RazorLight;
using SchoolPilot.Print.Interfaces;
using SchoolPilot.Print.Model;

namespace SchoolPilot.Print.Services
{
    public class PrintService : IPrintService
    {
        private readonly IPrintEngine _printEngine;
        private readonly string _templatesRoot;

        public PrintService(IPrintEngine printEngine, IHostEnvironment hostEnvironment)
        {
            _printEngine = printEngine;

            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Templates"),
                Path.Combine(hostEnvironment.ContentRootPath, "Templates"),
            };

            _templatesRoot = candidates.FirstOrDefault(Directory.Exists)
                ?? candidates[0];

            if (!Directory.Exists(_templatesRoot))
                Directory.CreateDirectory(_templatesRoot);
        }

        public async Task<string> RenderRazorViewAsync<T>(string templateName, T model) where T : class
        {
            var candidates = new[]
            {
                Path.Combine(_templatesRoot, $"{templateName}.cshtml"),
                Path.Combine(_templatesRoot, "print", $"{templateName}.cshtml"),
                Path.Combine(_templatesRoot, "Shared", $"{templateName}.cshtml"),
            };

            var file = candidates.FirstOrDefault(File.Exists)
                ?? throw new FileNotFoundException(
                    $"Template '{templateName}.cshtml' not found. Searched:\n" +
                    string.Join("\n", candidates));

            var root = Path.GetDirectoryName(file)!;
            var key = Path.GetFileName(file);

            var engine = new RazorLightEngineBuilder()
                .UseFileSystemProject(root)
                .UseMemoryCachingProvider()
#if DEBUG
                .EnableDebugMode()
#endif
                .Build();

            return await engine.CompileRenderAsync(key, model);
        }

        public async Task<byte[]> GeneratePdfAsync<T>(string templateName, T model) where T : class
        {
            var html = await RenderRazorViewAsync(templateName, model);
            var landscape = ResolveLandscape(model);
            return await _printEngine.ConvertHtmlToPdfAsync(html, landscape);
        }

        public async Task<byte[]> GenerateBatchPdfAsync<TBatch, TItem>(
            string templateName,
            TBatch batchModel,
            IEnumerable<TItem> items,
            Func<TBatch, TItem, TBatch> projectPerItem,
            bool landscape = false)
            where TBatch : class
            where TItem : class
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            var htmlDocs = new List<string>();

            foreach (var item in items)
            {
                var perItemModel = projectPerItem(batchModel, item);
                var html = await RenderRazorViewAsync(templateName, perItemModel);
                htmlDocs.Add(html);
            }

            if (htmlDocs.Count == 0)
                throw new InvalidOperationException(
                    $"No items were supplied to GenerateBatchPdfAsync for template '{templateName}'.");

            return await _printEngine.ConvertManyHtmlToSinglePdfAsync(htmlDocs, landscape);
        }

        private static bool ResolveLandscape<T>(T model) where T : class
        {
            return model switch
            {
                BroadsheetPrintModel b => b.Landscape,
                ClassTerminalReportsPrintModel c => c.Landscape,
                _ => false
            };
        }
    }
}