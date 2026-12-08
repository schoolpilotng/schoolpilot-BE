using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Infrastructure.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Classes
{
    public static class GetClassStudentScore
    {
        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid ClassId { get; set; }

            public Guid SubjectId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<StudentResultDto> Items { get; set; } = new();

            public bool StreamsAreActive { get; set; }

            public Result(List<StudentResultDto> items)
            {
                Items = items;
            }

            public Result(string error) : base(error) { }
        }

        public class StudentResultDto
        {
            public Guid StudentId { get; set; }
            public string StudentName { get; set; } = string.Empty;
            public List<AssessmentScoreDto> Scores { get; set; } = new();
        }

        public class AssessmentScoreDto
        {
            public Guid AssessmentId { get; set; }
            public string AssessmentName { get; set; } = string.Empty;
            public decimal? Score { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadSchoolPilotContext _context;
            private readonly ISubjectHelper _subjectHelper;

            public Handler(ReadSchoolPilotContext context, ISubjectHelper subjectHelper)
            {
                _context = context;
                _subjectHelper = subjectHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var classSubject = await _context.ClassSubjects
                    .Where(cs => cs.AccountId == request.AccountId &&
                                 cs.Id == request.SubjectId)
                    .Select(cs => new
                    {
                        cs.Subject,
                        cs.SubjectType,
                        cs.ApplicableStream
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (classSubject == null)
                    return new Result("Invalid subject selected.");

                var classRoom = await _context.Classes
                    .FirstOrDefaultAsync(c => c.Id == request.ClassId, cancellationToken);

                if (classRoom == null)
                    return new Result("Class not found.");

                var normalizedName = (classRoom.ClassName ?? string.Empty)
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

                var school = await _context.Schools
                    .FirstOrDefaultAsync(s =>
                        s.AccountId == request.AccountId &&
                        !s.IsDeprecated,
                        cancellationToken);

                if (school == null)
                    return new Result("School not found.");

                bool streamsActive = isSeniorClass &&
                    _subjectHelper.CanStudentChooseStream(
                        school,
                        classRoom.ClassName,
                        request.SchoolTerm);

                var studentQuery = _context.Students
                    .Where(s => s.AccountId == request.AccountId &&
                                s.ClassRoomId == request.ClassId &&
                                !s.IsDeprecated);

                switch (classSubject.Subject)
                {
                    case AcademicSubjects.ChristianReligiousKnowledge:
                        studentQuery = studentQuery
                            .Where(s => s.ReligiousSubject == ReligiousSubjects.CRS);
                        break;

                    case AcademicSubjects.IslamicReligiousKnowledge:
                        studentQuery = studentQuery
                            .Where(s => s.ReligiousSubject == ReligiousSubjects.IRS);
                        break;

                    case AcademicSubjects.IgboLanguage:
                        studentQuery = studentQuery
                            .Where(s => s.LanguageSubject == LanguageSubjects.IGBO);
                        break;

                    case AcademicSubjects.HausaLanguage:
                        studentQuery = studentQuery
                            .Where(s => s.LanguageSubject == LanguageSubjects.HAUSA);
                        break;

                    case AcademicSubjects.YorubaLanguage:
                        studentQuery = studentQuery
                            .Where(s => s.LanguageSubject == LanguageSubjects.YORUBA);
                        break;
                }

                bool isStreamScopedElective =
                    isSeniorClass &&
                    classSubject.SubjectType == SubjectAssignmentType.Elective &&
                    classSubject.ApplicableStream.HasValue;

                if (isStreamScopedElective && streamsActive)
                {
                    var applicableStream = classSubject.ApplicableStream!.Value;
                    studentQuery = studentQuery
                        .Where(s => s.SeniorClassStream == applicableStream);
                }

                var students = await studentQuery
                    .Select(s => new
                    {
                        s.Id,
                        s.FirstName,
                        s.LastName
                    })
                    .OrderBy(s => s.FirstName)
                    .ThenBy(s => s.LastName)
                    .ToListAsync(cancellationToken);

                if (!students.Any())
                {
                    if (isStreamScopedElective && streamsActive)
                        return new Result(
                            $"No students are currently on the " +
                            $"{classSubject.ApplicableStream} stream for this class.");

                    return new Result("No students found for this subject.");
                }

                var studentIds = students.Select(s => s.Id).ToList();

                var subjectAssessments = await _context.SubjectAssessments
                    .Where(a => a.AccountId == request.AccountId &&
                                a.Subject == classSubject.Subject)
                    .OrderBy(a => a.Order)
                    .ToListAsync(cancellationToken);

                if (!subjectAssessments.Any())
                    return new Result("No assessments configured for this subject.");

                var studentScores = await _context.StudentScores
                    .Where(ss => ss.AccountId == request.AccountId &&
                                 ss.ClassId == request.ClassId &&
                                 ss.SchoolSession == request.SchoolSession &&
                                 ss.SchoolTerm == request.SchoolTerm &&
                                 ss.SubjectId == request.SubjectId &&
                                 studentIds.Contains(ss.StudentId))
                    .Include(ss => ss.AssessmentScores)
                        .ThenInclude(a => a.SubjectAssessment)
                    .ToListAsync(cancellationToken);

                var result = new List<StudentResultDto>();

                foreach (var student in students)
                {
                    var studentScore = studentScores.FirstOrDefault(ss => ss.StudentId == student.Id);

                    var scores = subjectAssessments.Select(assessment =>
                    {
                        var assessmentScore = studentScore?.AssessmentScores
                            .FirstOrDefault(s => s.SubjectAssessmentId == assessment.Id);

                        return new AssessmentScoreDto
                        {
                            AssessmentId = assessment.Id,
                            AssessmentName = assessment.Name,
                            Score = assessmentScore?.Score
                        };
                    }).ToList();

                    result.Add(new StudentResultDto
                    {
                        StudentId = student.Id,
                        StudentName = $"{student.FirstName} {student.LastName}",
                        Scores = scores
                    });
                }

                return new Result(result)
                {
                    StreamsAreActive = streamsActive
                };
            }
        }
    }
}