using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Students
{
    public static class CreateStudentsBulk
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            [Required]
            public Guid ClassRoomId { get; set; }

            [Required]
            public List<StudentBulkModel> Students { get; set; } = new();
        }

        [UsedImplicitly]
        public class StudentBulkModel
        {
            [Required, MaxLength(100)]
            public string FirstName { get; set; }

            [Required, MaxLength(100)]
            public string LastName { get; set; }

            [Required]
            public string Gender { get; set; }

            [Required]
            public string ReligiousSubject { get; set; }

            [Required]
            public string LanguageSubject { get; set; }

            /// <summary>
            /// Stream for senior-secondary classes (SS1/SS2/SS3).
            /// Required when the target class is senior; ignored otherwise.
            /// </summary>
            public StreamType? SeniorClassStream { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public int CreatedCount { get; set; }
            public string Message { get; set; }

            public Result(string message) : base(message)
            {
                Message = message;
            }

            public Result(int createdCount)
                : base(HttpStatusCode.Created)
            {
                CreatedCount = createdCount;
                Message = $"{createdCount} students created successfully";
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _writeContext;
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IStudentNumberGenerator _studentNumberGenerator;

            public Handler(
                ReadWriteSchoolPilotContext writeContext,
                ReadSchoolPilotContext readContext,
                IStudentNumberGenerator studentNumberGenerator)
            {
                _writeContext = writeContext;
                _readContext = readContext;
                _studentNumberGenerator = studentNumberGenerator;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s =>
                        s.AccountId == request.AccountId &&
                        !s.IsDeprecated,
                        cancellationToken);

                if (school == null)
                {
                    return new Result("No active school found for this account");
                }

                var classRoom = await _readContext.Classes
                    .FirstOrDefaultAsync(c =>
                        c.Id == request.ClassRoomId &&
                        c.AccountId == request.AccountId &&
                        !c.IsDeprecated,
                        cancellationToken);

                if (classRoom == null)
                {
                    return new Result("The selected class is invalid");
                }

                // Class-level senior detection — the same rule used everywhere else.
                // SS1/SS2/SS3, "SS 1", "S.S.S.1", etc.
                bool isSeniorClass = IsSeniorClassName(classRoom.ClassName);

                if (isSeniorClass)
                {
                    var missing = new List<string>();
                    foreach (var s in request.Students)
                    {
                        if (!s.SeniorClassStream.HasValue)
                        {
                            missing.Add($"{s.FirstName} {s.LastName}".Trim());
                            continue;
                        }
                        if (!Enum.IsDefined(typeof(StreamType), s.SeniorClassStream.Value))
                        {
                            return new Result(
                                $"Invalid stream value for {s.FirstName} {s.LastName}. " +
                                $"Allowed: Science, Arts, Commercial.");
                        }
                    }

                    if (missing.Count > 0)
                    {
                        var preview = string.Join(", ", missing.Take(5));
                        var suffix = missing.Count > 5 ? $", +{missing.Count - 5} more" : "";
                        return new Result(
                            $"A stream is required for every student in a senior-secondary class. " +
                            $"Missing for: {preview}{suffix}.");
                    }
                }
                else
                {
                    // Non-senior classes must not carry a stream.
                    var stray = request.Students
                        .Where(s => s.SeniorClassStream.HasValue)
                        .ToList();
                    if (stray.Count > 0)
                    {
                        return new Result(
                            "A stream must not be provided for a non-senior-secondary class.");
                    }
                }

                var location = await _readContext.SchoolLocations
                    .FirstOrDefaultAsync(l =>
                        l.SchoolId == school.Id &&
                        l.AccountId == request.AccountId &&
                        !l.IsDeprecated,
                        cancellationToken);

                if (location == null)
                {
                    return new Result("No active school location found for this school");
                }

                var sequence = await _studentNumberGenerator.GetSequenceAsync(school.Id, cancellationToken);

                var students = new List<Student>();
                var offset = 0;

                foreach (var s in request.Students)
                {
                    if (!TryParseGender(s.Gender, out var gender))
                    {
                        return new Result(
                            $"Invalid gender '{s.Gender}' for student {s.FirstName} {s.LastName}. " +
                            $"Allowed: Male, Female");
                    }

                    if (!TryParseReligiousSubject(s.ReligiousSubject, out var religiousSubject))
                    {
                        return new Result(
                            $"Invalid religious subject '{s.ReligiousSubject}' for student {s.FirstName} {s.LastName}. " +
                            $"Allowed: CRS, IRS");
                    }

                    if (!TryParseLanguageSubject(s.LanguageSubject, out var languageSubject))
                    {
                        return new Result(
                            $"Invalid language subject '{s.LanguageSubject}' for student {s.FirstName} {s.LastName}. " +
                            $"Allowed: Hausa, Yoruba, Igbo");
                    }

                    var studentUniqueId = _studentNumberGenerator.Format(sequence, offset);
                    offset++;

                    students.Add(new Student
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = request.AccountId,
                        SchoolId = school.Id,
                        FirstName = s.FirstName.Trim(),
                        LastName = s.LastName.Trim(),
                        StudentUniqueId = studentUniqueId,
                        Gender = gender,
                        SchoolLocationId = location.Id,
                        ClassRoomId = classRoom.Id,
                        SeniorClassStream = isSeniorClass ? s.SeniorClassStream : null,
                        Status = StudentStatus.Active,

                        ReligiousSubject = religiousSubject,
                        LanguageSubject = languageSubject,
                    });
                }

                var distinctIds = students.Select(s => s.StudentUniqueId).Distinct().Count();
                if (distinctIds != students.Count)
                {
                    Logger.Error($"Duplicate StudentUniqueIds in batch: {students.Count} rows, {distinctIds} unique");
                    return new Result("Duplicate student IDs detected — please try again.");
                }

                try
                {
                    await _writeContext.Students.AddRangeAsync(students, cancellationToken);

                    foreach (var student in students)
                    {
                        await StudentClassHistoryHelper.RecordInitialEnrolmentAsync(
                            _writeContext,
                            request.AccountId,
                            student.Id,
                            student.ClassRoomId,
                            school.CurrentSessions,
                            school.CurrentTerm,
                            "Bulk enrolment",
                            cancellationToken);
                    }

                    await _writeContext.SaveChangesAsync(cancellationToken);

                    Logger.Info($"Bulk created {students.Count} students for AccountId {request.AccountId}");
                    return new Result(students.Count);
                }
                catch (DbUpdateException ex)
                {
                    Logger.Error(ex, "Bulk student creation failed");
                    var detail = ex.InnerException?.Message ?? ex.Message;
                    return new Result($"Failed to create students: {detail}");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Bulk student creation failed unexpectedly");
                    return new Result("Failed to create students in bulk");
                }
            }

            private static bool IsSeniorClassName(string? className)
            {
                if (string.IsNullOrEmpty(className)) return false;
                var normalized = className.Replace(" ", string.Empty)
                                          .Replace(".", string.Empty)
                                          .ToUpperInvariant();

                return normalized.StartsWith("SS1") ||
                       normalized.StartsWith("SS2") ||
                       normalized.StartsWith("SS3") ||
                       normalized.StartsWith("SSS1") ||
                       normalized.StartsWith("SSS2") ||
                       normalized.StartsWith("SSS3");
            }

            private static bool TryParseGender(string value, out Gender gender)
            {
                gender = default;
                if (string.IsNullOrWhiteSpace(value)) return false;
                return Enum.TryParse(value, ignoreCase: true, out gender);
            }

            private static bool TryParseReligiousSubject(string value, out ReligiousSubjects subject)
            {
                subject = default;
                if (string.IsNullOrWhiteSpace(value)) return false;

                var normalized = value.Trim().ToUpperInvariant();
                switch (normalized)
                {
                    case "CRS":
                    case "CHRISTIAN":
                    case "CHRISTIANRELIGIOUSSTUDIES":
                        subject = ReligiousSubjects.CRS;
                        return true;

                    case "IRS":
                    case "ISLAMIC":
                    case "ISLAMICRELIGIOUSSTUDIES":
                        subject = ReligiousSubjects.IRS;
                        return true;

                    default:
                        return Enum.TryParse(value, ignoreCase: true, out subject);
                }
            }

            private static bool TryParseLanguageSubject(string value, out LanguageSubjects subject)
            {
                subject = default;
                if (string.IsNullOrWhiteSpace(value)) return false;
                return Enum.TryParse(value, ignoreCase: true, out subject);
            }
        }
    }
}