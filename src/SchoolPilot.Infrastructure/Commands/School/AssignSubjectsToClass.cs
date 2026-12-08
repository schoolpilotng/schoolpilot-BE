using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Helpers;
using System.Net;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class AssignSubjectsToClass
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        // Placeholder IDs that must never be persisted.
        private static readonly HashSet<int> PlaceholderIds = new()
        {
            //(int)SeniorCoreSubject.NigerianLanguage,
            //(int)SeniorCoreSubject.TradeOrEntrepreneurship,
        };

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }

            public List<SubjectAssignment> SubjectAssignments { get; set; } = new();
        }

        public class SubjectAssignment
        {
            public AcademicSubjects SubjectId { get; set; }
            public SubjectAssignmentType SubjectType { get; set; }
            public StreamType? ApplicableStream { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public string Message { get; set; }

            public Result(string errorMessage) : base(errorMessage)
            {
                Message = errorMessage;
            }

            public Result(HttpStatusCode status, string message) : base(status)
            {
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var schoolClass = await _context.Classes
                    .FirstOrDefaultAsync(c =>
                        c.Id == request.ClassId &&
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated,
                        cancellationToken);

                if (schoolClass == null)
                    return new Result("Class not found");

                var normalizedName = (schoolClass.ClassName ?? string.Empty)
                    .Replace(" ", string.Empty)
                    .Replace(".", string.Empty)
                    .ToUpperInvariant();

                bool isSeniorClass =
                    normalizedName.StartsWith("SS1") ||
                    normalizedName.StartsWith("SS2") ||
                    normalizedName.StartsWith("SS3") ||
                    normalizedName.StartsWith("SSS1") ||
                    normalizedName.StartsWith("SSS2") ||
                    normalizedName.StartsWith("SSS3");

                // ─── NEW: shape validations ──────────────────────────────────
                // (A) Core must not carry a stream
                if (request.SubjectAssignments.Any(a =>
                        a.SubjectType == SubjectAssignmentType.Core &&
                        a.ApplicableStream.HasValue &&
                        a.ApplicableStream != StreamType.None))
                    return new Result(HttpStatusCode.BadRequest,
                        "Core subjects must not be tied to a stream. " +
                        "Send them with ApplicableStream = None.");

                // (B) Elective must carry a stream
                if (request.SubjectAssignments.Any(a =>
                        a.SubjectType == SubjectAssignmentType.Elective &&
                        (!a.ApplicableStream.HasValue || a.ApplicableStream == StreamType.None)))
                    return new Result(HttpStatusCode.BadRequest,
                        "Elective subjects must specify a stream (Science, Arts, or Commercial).");

                // (C) Senior: equal electives per stream, and zero-or-all
                if (isSeniorClass)
                {
                    int sci = request.SubjectAssignments.Count(a =>
                        a.SubjectType == SubjectAssignmentType.Elective && a.ApplicableStream == StreamType.Science);
                    int art = request.SubjectAssignments.Count(a =>
                        a.SubjectType == SubjectAssignmentType.Elective && a.ApplicableStream == StreamType.Arts);
                    int com = request.SubjectAssignments.Count(a =>
                        a.SubjectType == SubjectAssignmentType.Elective && a.ApplicableStream == StreamType.Commercial);

                    if (sci + art + com > 0 && !(sci > 0 && sci == art && art == com))
                        return new Result(HttpStatusCode.BadRequest,
                            $"Each stream must have the same number of electives. " +
                            $"Science: {sci}, Arts: {art}, Commercial: {com}.");
                }
                else
                {
                    // (D) Non-senior: no streams at all
                    if (request.SubjectAssignments.Any(a =>
                            a.ApplicableStream.HasValue && a.ApplicableStream != StreamType.None))
                        return new Result(HttpStatusCode.BadRequest,
                            "Streams only apply to senior-secondary classes.");
                }

                // Reject placeholder subject IDs. The FE disables them, but
                // a malformed request should not be able to store them.
                var placeholderAssignments = request.SubjectAssignments
                    .Where(a => PlaceholderIds.Contains((int)a.SubjectId))
                    .ToList();
                if (placeholderAssignments.Any())
                {
                    return new Result(
                        HttpStatusCode.BadRequest,
                        $"Placeholder subject(s) cannot be assigned to a class: " +
                        $"{string.Join(", ", placeholderAssignments.Select(a => (int)a.SubjectId))}. " +
                        $"Pick a specific language/trade subject instead.");
                }

                // No mandatory-stream check. For senior classes:
                //   - ApplicableStream = null → core subject (every student)
                //   - ApplicableStream = 1/2/3 → Science / Arts / Commercial elective
                // For non-senior classes, ApplicableStream is always null.

                var existingClassSubjects = await _context.ClassSubjects
                    .Where(cs => cs.ClassRoomId == request.ClassId)
                    .ToListAsync(cancellationToken);

                // Deduplicate on (Subject, Stream) so the same subject can
                // appear once per stream in senior classes. For non-senior,
                // Stream is always null so it reduces to (Subject).
                static string Key(AcademicSubjects subject, StreamType? stream) =>
                    stream == null ? $"{subject}" : $"{subject}::{stream}";

                var incoming = request.SubjectAssignments
                    .GroupBy(a => Key(a.SubjectId, isSeniorClass ? a.ApplicableStream : null))
                    .Select(g => g.First())
                    .ToList();

                var incomingKeys = incoming
                    .Select(a => Key(a.SubjectId, isSeniorClass ? a.ApplicableStream : null))
                    .ToHashSet();

                var subjectsToDelete = existingClassSubjects
                    .Where(cs => !incomingKeys.Contains(Key(cs.Subject, cs.ApplicableStream)))
                    .ToList();

                var subjectsToKeep = existingClassSubjects
                    .Where(cs => incomingKeys.Contains(Key(cs.Subject, cs.ApplicableStream)))
                    .ToList();

                var existingKeys = existingClassSubjects
                    .Select(cs => Key(cs.Subject, cs.ApplicableStream))
                    .ToHashSet();

                var subjectsToAdd = incoming
                    .Where(a => !existingKeys.Contains(Key(a.SubjectId, isSeniorClass ? a.ApplicableStream : null)))
                    .Select(a => new ClassSubject
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = request.AccountId,
                        ClassRoomId = request.ClassId,
                        Subject = a.SubjectId,
                        SubjectType = a.SubjectType,
                        ApplicableStream = isSeniorClass ? a.ApplicableStream : null,
                    })
                    .ToList();

                if (subjectsToDelete.Any())
                {
                    _context.ClassSubjects.RemoveRange(subjectsToDelete);
                    Logger.Info($"Removing {subjectsToDelete.Count} subjects from class {schoolClass.ClassName}");
                }

                if (subjectsToAdd.Any())
                {
                    await _context.ClassSubjects
                        .AddRangeAsync(subjectsToAdd, cancellationToken);
                    Logger.Info($"Adding {subjectsToAdd.Count} new subjects to class {schoolClass.ClassName}");
                }

                foreach (var existing in subjectsToKeep)
                {
                    var key = Key(existing.Subject, existing.ApplicableStream);
                    var match = incoming.FirstOrDefault(a =>
                        Key(a.SubjectId, isSeniorClass ? a.ApplicableStream : null) == key);

                    if (match == null) continue;

                    if (existing.SubjectType != match.SubjectType)
                        existing.SubjectType = match.SubjectType;

                    var newStream = isSeniorClass ? match.ApplicableStream : null;
                    if (existing.ApplicableStream != newStream)
                        existing.ApplicableStream = newStream;
                }

                await _context.ActivityLogs.AddAsync(new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = schoolClass.Id,
                    DomainType = ActivityDomainType.Class,
                    EntityId = schoolClass.Id,
                    EntityType = ActivityEntityType.Class,
                    ActionId = (int)ActivityLogClassAction.AssignSubjects,
                    EntityName = schoolClass.ClassName
                }, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                Logger.Info($"Successfully updated subjects for class {schoolClass.ClassName}. " +
                           $"Added: {subjectsToAdd.Count}, Removed: {subjectsToDelete.Count}, " +
                           $"Updated: {subjectsToKeep.Count}");

                return new Result(HttpStatusCode.OK, "Subjects updated successfully");
            }
        }
    }
}