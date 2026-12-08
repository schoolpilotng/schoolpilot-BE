

namespace SchoolPilot.Print.Interfaces
{
    public interface IPrintService
    {
        Task<byte[]> GeneratePdfAsync<T>(string templateName, T model) where T : class;
        Task<string> RenderRazorViewAsync<T>(string templateName, T model) where T : class;

        Task<byte[]> GenerateBatchPdfAsync<TBatch, TItem>(
            string templateName,
            TBatch batchModel,
            IEnumerable<TItem> items,
            System.Func<TBatch, TItem, TBatch> projectPerItem,
            bool landscape = false)
            where TBatch : class
            where TItem : class;
    }
}
