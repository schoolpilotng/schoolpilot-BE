using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Students;

namespace SchoolPilot.Data.Helpers
{
    /// <summary>
    /// Encapsulates the "close current history row, open a new one"
    /// pattern used whenever a student's class changes.
    ///
    /// Callers MUST also update student.ClassRoomId themselves
    /// (this helper only manages the history table).
    /// </summary>
    public static class StudentClassHistoryHelper
    {
        /// <summary>
        /// Records that a student has just been enrolled in a new class,
        /// with no prior row (fresh enrolment).
        /// </summary>
        public static async Task RecordInitialEnrolmentAsync(
            ReadWriteSchoolPilotContext context,
            Guid accountId,
            Guid studentId,
            Guid classRoomId,
            SchoolSessions? session,
            SchoolTerms? term,
            string? notes,
            CancellationToken ct)
        {
            var now = DateTime.UtcNow;

            await context.StudentClassHistories.AddAsync(new StudentClassHistory
            {
                Id = SequentialGuid.Create(),
                AccountId = accountId,
                StudentId = studentId,
                ClassRoomId = classRoomId,
                Session = session,
                Term = term,
                EffectiveFrom = now,
                EffectiveTo = null,
                ExitReason = null,
                Notes = notes ?? "Initial enrolment",
                CreatedOn = now,
            }, ct);
        }

        /// <summary>
        /// Closes the student's current open history row and opens a new one.
        /// Used for promotions, transfers, and any other class change.
        /// </summary>
        public static async Task ChangeClassAsync(
            ReadWriteSchoolPilotContext context,
            Guid accountId,
            Guid studentId,
            Guid newClassRoomId,
            SchoolSessions session,
            SchoolTerms term,
            StudentClassExitReason exitReason,
            string? notes,
            DateTime effectiveAt,
            CancellationToken ct)
        {
            // Close the current open row
            var openRow = await context.StudentClassHistories
                .FirstOrDefaultAsync(h => h.AccountId == accountId
                    && h.StudentId == studentId
                    && h.EffectiveTo == null, ct);

            if (openRow != null)
            {
                openRow.EffectiveTo = effectiveAt;
                openRow.ExitReason = exitReason;
                openRow.ModifiedOn = effectiveAt;

                if (!string.IsNullOrWhiteSpace(notes))
                {
                    openRow.Notes = string.IsNullOrWhiteSpace(openRow.Notes)
                        ? notes
                        : openRow.Notes + " | " + notes;
                }
            }

            // Open the new row
            await context.StudentClassHistories.AddAsync(new StudentClassHistory
            {
                Id = SequentialGuid.Create(),
                AccountId = accountId,
                StudentId = studentId,
                ClassRoomId = newClassRoomId,
                Session = session,
                Term = term,
                EffectiveFrom = effectiveAt,
                EffectiveTo = null,
                ExitReason = null,
                Notes = notes,
                CreatedOn = effectiveAt,
            }, ct);
        }

        /// <summary>
        /// Closes the student's current open history row without opening a new one.
        /// Used for graduation and withdrawal.
        /// </summary>
        public static async Task CloseCurrentAsync(
            ReadWriteSchoolPilotContext context,
            Guid accountId,
            Guid studentId,
            StudentClassExitReason exitReason,
            string? notes,
            DateTime effectiveAt,
            CancellationToken ct)
        {
            var openRow = await context.StudentClassHistories
                .FirstOrDefaultAsync(h => h.AccountId == accountId
                    && h.StudentId == studentId
                    && h.EffectiveTo == null, ct);

            if (openRow != null)
            {
                openRow.EffectiveTo = effectiveAt;
                openRow.ExitReason = exitReason;
                openRow.ModifiedOn = effectiveAt;

                if (!string.IsNullOrWhiteSpace(notes))
                {
                    openRow.Notes = string.IsNullOrWhiteSpace(openRow.Notes)
                        ? notes
                        : openRow.Notes + " | " + notes;
                }
            }
        }
    }

    /// <summary>
    /// Query helpers for reading class rosters historically.
    /// </summary>
    public static class ClassRosterHelper
    {
        /// <summary>
        /// Returns the IDs of all students who were in the given class
        /// for the given session/term.
        ///
        /// Works for past terms (closed rows), current terms (open rows),
        /// and returns empty for future terms (no rows yet).
        /// </summary>
        public static async Task<List<Guid>> GetStudentIdsInClassAsync(
            ReadSchoolPilotContext context,
            Guid accountId,
            Guid classRoomId,
            SchoolSessions session,
            SchoolTerms term,
            CancellationToken ct)
        {
            return await context.StudentClassHistories
                .Where(h => h.AccountId == accountId
                    && h.ClassRoomId == classRoomId
                    && h.Session == session
                    && h.Term == term
                    //&& !h.IsDeprecated
                    )
                .Select(h => h.StudentId)
                .Distinct()
                .ToListAsync(ct);
        }
    }
}