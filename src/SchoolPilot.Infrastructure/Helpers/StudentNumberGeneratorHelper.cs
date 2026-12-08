using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Helpers
{
    public interface IStudentNumberGenerator
    {
        Task<StudentNumberSequence> GetSequenceAsync(Guid schoolId, CancellationToken ct);

        string Format(StudentNumberSequence sequence, int offset);

        Task<string> GenerateAsync(Guid schoolId, CancellationToken ct);
    }

    public class StudentNumberSequence
    {
        public string ShortCode { get; set; } = string.Empty;
        public int StartNumber { get; set; }
    }

    public class StudentNumberGeneratorHelper : IStudentNumberGenerator
    {
        private readonly ReadSchoolPilotContext _context;

        public StudentNumberGeneratorHelper(ReadSchoolPilotContext context)
        {
            _context = context;
        }

        public async Task<StudentNumberSequence> GetSequenceAsync(Guid schoolId, CancellationToken ct)
        {
            var shortCode = await _context.Schools
                .Where(s => s.Id == schoolId)
                .Select(s => s.ShortCode)
                .FirstAsync(ct);

            if (string.IsNullOrWhiteSpace(shortCode))
            {
                throw new InvalidOperationException(
                    $"School {schoolId} has no ShortCode. Set one before admitting students.");
            }

            var lastNumber = await _context.Students
                .Where(s => s.SchoolId == schoolId)
                .OrderByDescending(s => s.CreatedOn)
                .Select(s => s.StudentUniqueId)
                .FirstOrDefaultAsync(ct);

            int nextNumber = 1;
            if (!string.IsNullOrWhiteSpace(lastNumber))
            {
                var dashIndex = lastNumber.LastIndexOf('-');
                if (dashIndex >= 0 &&
                    int.TryParse(lastNumber.Substring(dashIndex + 1), out var parsed))
                {
                    nextNumber = parsed + 1;
                }
            }

            return new StudentNumberSequence
            {
                ShortCode = shortCode,
                StartNumber = nextNumber,
            };
        }

        public string Format(StudentNumberSequence sequence, int offset)
        {
            return $"{sequence.ShortCode}-{sequence.StartNumber + offset:D4}";
        }

        public async Task<string> GenerateAsync(Guid schoolId, CancellationToken ct)
        {
            var seq = await GetSequenceAsync(schoolId, ct);
            return Format(seq, 0);
        }
    }
}