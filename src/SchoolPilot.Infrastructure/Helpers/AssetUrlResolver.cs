

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Helpers
{
    public static class AssetUrlResolver
    {
        /// <summary>
        /// Given a set of asset IDs, returns a dictionary of assetId → publicUrl.
        /// </summary>
        public static async Task<Dictionary<Guid, string>> ResolveAsync(
            ReadSchoolPilotContext context,
            Guid accountId,
            IEnumerable<Guid?> assetIds,
            CancellationToken ct)
        {
            var ids = assetIds
                .Where(x => x.HasValue && x.Value != Guid.Empty)
                .Select(x => x!.Value)
                .Distinct()
                .ToList();

            if (!ids.Any()) return new Dictionary<Guid, string>();

            return await context.StoredFilesMetadatas
                .Where(f => f.AccountId == accountId
                         && ids.Contains(f.Id)
                         && !f.IsDeprecated)
                .Select(f => new { f.Id, f.PublicUrl })
                .ToDictionaryAsync(f => f.Id, f => f.PublicUrl, ct);
        }
    }
}
