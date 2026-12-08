using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities.Schools;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface ISubjectHelper
    {
        AcademicSubjects GetCanonical(AcademicSubjects subject);

        IReadOnlyDictionary<AcademicSubjects, AcademicSubjects[]> Groups { get; }

        bool CanStudentChooseStream(BaseSchool school, string? className, SchoolTerms? term);
    }

    public class SubjectHelper : ISubjectHelper
    {
        public IReadOnlyDictionary<AcademicSubjects, AcademicSubjects[]> Groups { get; } =
            new Dictionary<AcademicSubjects, AcademicSubjects[]>
            {
            {
                AcademicSubjects.ChristianReligiousKnowledge,
                new[] { AcademicSubjects.ChristianReligiousKnowledge, AcademicSubjects.IslamicReligiousKnowledge }
            },
            {
                AcademicSubjects.IgboLanguage,
                new[] { AcademicSubjects.IgboLanguage, AcademicSubjects.HausaLanguage, AcademicSubjects.YorubaLanguage }
            }
            };

        public AcademicSubjects GetCanonical(AcademicSubjects subject)
        {
            foreach (var group in Groups)
            {
                if (group.Value.Contains(subject))
                    return group.Key;
            }

            return subject;
        }

        public bool CanStudentChooseStream(
        BaseSchool school,
        string? className,
        SchoolTerms? term)
        {
            var level = ParseLevel(className);
            if (level == null) return false;

            var (startLevel, startTerm) = school.StreamSelectionStart switch
            {
                StreamSelectionStart.SS1Term1 => (SchoolClassRooms.SSS1, SchoolTerms.FirstTerm),
                StreamSelectionStart.SS1Term2 => (SchoolClassRooms.SSS1, SchoolTerms.SecondTerm),
                StreamSelectionStart.SS2Term1 => (SchoolClassRooms.SSS2, SchoolTerms.FirstTerm),
                _ => (SchoolClassRooms.SSS3, SchoolTerms.ThirdTerm),
            };

            return Rank(level.Value, term) >= Rank(startLevel, startTerm);
        }

        private static int Rank(SchoolClassRooms level, SchoolTerms? term)
        => ((int)level - 1) * 3 + (int)(term ?? SchoolTerms.FirstTerm);

        private static SchoolClassRooms? ParseLevel(string? className)
        {
            if (string.IsNullOrWhiteSpace(className)) return null;
            var n = className.Replace(" ", "").Replace(".", "").ToUpperInvariant();

            if (n.StartsWith("SSS1") || n.StartsWith("SS1")) return SchoolClassRooms.SSS1;
            if (n.StartsWith("SSS2") || n.StartsWith("SS2")) return SchoolClassRooms.SSS2;
            if (n.StartsWith("SSS3") || n.StartsWith("SS3")) return SchoolClassRooms.SSS3;
            if (n.StartsWith("JSS1")) return SchoolClassRooms.JSS1;
            if (n.StartsWith("JSS2")) return SchoolClassRooms.JSS2;
            if (n.StartsWith("JSS3")) return SchoolClassRooms.JSS3;
            // Add primary/nursery if you have them in SchoolClassRooms.
            return null;
        }
    }
}
