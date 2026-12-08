using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface IClassPromotionMap
    {
        Dictionary<Guid, Guid?> Build(IEnumerable<(Guid Id, string ClassName)> classes);
    }

    /// <summary>
    /// Single source of truth for "which class does each class promote into".
    /// Used by both PreviewSchoolRollover and RollOverSchoolSession.
    /// </summary>
    public class ClassPromotionMap : IClassPromotionMap
    {
        /// <summary>
        /// Returns ClassId -> next ClassId (null = highest class, students graduate).
        /// Classes whose name is not a SchoolClassRooms description are NOT in the result,
        /// so callers can detect them with ContainsKey and avoid guessing.
        /// </summary>
        public Dictionary<Guid, Guid?> Build(IEnumerable<(Guid Id, string ClassName)> classes)
        {
            // SchoolClassRooms is declared in promotion order:
            // Nursery 1..3, Primary 1..6, JSS 1..3, SSS 1..3
            var orderByClassName = Enum.GetValues<SchoolClassRooms>()
                .ToDictionary(v => v.GetEnumDescription().Trim(), v => (int)v, StringComparer.OrdinalIgnoreCase);

            var ordered = classes
                .Where(c => !string.IsNullOrWhiteSpace(c.ClassName)
                    && orderByClassName.ContainsKey(c.ClassName.Trim()))
                .Select(c => (c.Id, Order: orderByClassName[c.ClassName.Trim()]))
                .OrderBy(c => c.Order)
                .ToList();

            var map = new Dictionary<Guid, Guid?>();
            for (int i = 0; i < ordered.Count; i++)
            {
                map[ordered[i].Id] = i + 1 < ordered.Count ? ordered[i + 1].Id : (Guid?)null;
            }

            return map;
        }
    }
}