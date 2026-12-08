

using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities.Schools;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface IPromotionStreamHelper
    {
        bool StreamRequiredNow(BaseSchool school, string? currentClassName, SchoolTerms currentTerm);

        bool StreamRequiredAtDestination(BaseSchool school, string? destinationClassName, SchoolTerms destinationTerm);
    }
    public class PromotionStreamHelper : IPromotionStreamHelper
    {
        public bool StreamRequiredAtDestination(
            BaseSchool school,
            string? destinationClassName,
            SchoolTerms destinationTerm)
        {
            var level = ParseLevel(destinationClassName);
            if (level == null) return false;

            var (startLevel, startTerm) = school.StreamSelectionStart switch
            {
                StreamSelectionStart.SS1Term1 => (SchoolClassRooms.SSS1, SchoolTerms.FirstTerm),
                StreamSelectionStart.SS1Term2 => (SchoolClassRooms.SSS1, SchoolTerms.SecondTerm),
                StreamSelectionStart.SS2Term1 => (SchoolClassRooms.SSS2, SchoolTerms.FirstTerm),
                _ => (SchoolClassRooms.SSS3, SchoolTerms.ThirdTerm),
            };

            var destRank = Rank(level.Value, destinationTerm);
            var startRank = Rank(startLevel, startTerm);

            return destRank >= startRank;
        }

        /// <summary>
        /// Convenience: is the student required to have a stream right now?
        /// True when threshold met at (currentClass, currentTerm).
        /// </summary>
        public bool StreamRequiredNow(
            BaseSchool school,
            string? currentClassName,
            SchoolTerms currentTerm)
            => StreamRequiredAtDestination(school, currentClassName, currentTerm);

        private static int Rank(SchoolClassRooms level, SchoolTerms term)
            => ((int)level - 1) * 3 + (int)term;

        private SchoolClassRooms? ParseLevel(string? className)
        {
            if (string.IsNullOrWhiteSpace(className)) return null;
            var n = className.Replace(" ", "").Replace(".", "").ToUpperInvariant();

            if (n.StartsWith("SSS1") || n.StartsWith("SS1")) return SchoolClassRooms.SSS1;
            if (n.StartsWith("SSS2") || n.StartsWith("SS2")) return SchoolClassRooms.SSS2;
            if (n.StartsWith("SSS3") || n.StartsWith("SS3")) return SchoolClassRooms.SSS3;
            if (n.StartsWith("JSS1")) return SchoolClassRooms.JSS1;
            if (n.StartsWith("JSS2")) return SchoolClassRooms.JSS2;
            if (n.StartsWith("JSS3")) return SchoolClassRooms.JSS3;
            return null;
        }
    }
}
