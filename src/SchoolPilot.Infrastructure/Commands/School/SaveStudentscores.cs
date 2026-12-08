

using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class SaveStudentscores
    {
        public class Command : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }
            public Guid SubjectId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }

            public List<StudentScoreInputDto> Students { get; set; } = new();
        }

        public class StudentScoreInputDto
        {
            public Guid StudentId { get; set; }
            public List<AssessmentScoreInputDto> Scores { get; set; } = new();
        }

        public class AssessmentScoreInputDto
        {
            public Guid SubjectAssessmentId { get; set; }
            public decimal? Score { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Result(string message) : base(message) { }
            public Result(HttpStatusCode status) : base(status) { }
            public Result() : base(HttpStatusCode.OK) { }
        }

        public class Handler : IRequestHandler<Command, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
            {
                var subject = await _context.ClassSubjects
                    .Where(s => s.AccountId == request.AccountId &&
                                s.Id == request.SubjectId)
                    .Select(s => s.Subject)
                    .FirstOrDefaultAsync(cancellationToken);

                if (subject == default)
                    return new Result("Invalid subject selected.");

                var assessments = await _context.SubjectAssessments
                    .Where(a => a.AccountId == request.AccountId &&
                                a.Subject == subject)
                    .ToListAsync(cancellationToken);

                if (!assessments.Any())
                    return new Result("No assessments configured for this subject.");

                var assessmentIds = assessments.Select(a => a.Id).ToHashSet();
                var studentIds = request.Students.Select(s => s.StudentId).ToList();

                var studentScores = await _context.StudentScores
                    .Where(ss => ss.AccountId == request.AccountId &&
                                 ss.ClassId == request.ClassId &&
                                 ss.SchoolSession == request.SchoolSession &&
                                 ss.SchoolTerm == request.SchoolTerm &&
                                 ss.SubjectId == request.SubjectId &&
                                 studentIds.Contains(ss.StudentId))
                    .Include(ss => ss.AssessmentScores)
                    .ToListAsync(cancellationToken);

                var studentScoreMap = studentScores.ToDictionary(x => x.StudentId);
                var changesMade = false;

                foreach (var studentInput in request.Students)
                {
                    if (!studentScoreMap.TryGetValue(studentInput.StudentId, out var studentScore))
                    {
                        studentScore = new StudentScore
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            StudentId = studentInput.StudentId,
                            SubjectId = request.SubjectId,
                            ClassId = request.ClassId,
                            SchoolSession = request.SchoolSession,
                            SchoolTerm = request.SchoolTerm
                        };

                        _context.StudentScores.Add(studentScore);
                        studentScoreMap[studentInput.StudentId] = studentScore;
                        changesMade = true;
                    }

                    var existingScores = studentScore.AssessmentScores
                        .Where(a => assessmentIds.Contains(a.SubjectAssessmentId))
                        .ToDictionary(a => a.SubjectAssessmentId);

                    foreach (var assessment in assessments)
                    {
                        var incoming = studentInput.Scores
                            .FirstOrDefault(s => s.SubjectAssessmentId == assessment.Id);

                        existingScores.TryGetValue(assessment.Id, out var existing);
                        var incomingScore = incoming?.Score;

                        if (existing == null)
                        {
                            if (incoming != null)
                            {
                                studentScore.AssessmentScores.Add(new StudentAssessmentScore
                                {
                                    Id = SequentialGuid.Create(),
                                    AccountId = request.AccountId,
                                    StudentScoreId = studentScore.Id,
                                    SubjectAssessmentId = assessment.Id,
                                    Score = incomingScore
                                });

                                changesMade = true;
                            }
                        }
                        else if (HasScoreChanged(existing.Score, incomingScore))
                        {
                            existing.Score = incomingScore;
                            changesMade = true;
                        }
                    }
                }

                if (!changesMade)
                    return new Result("No changes were made.");

                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                    return new Result();
                }
                catch (DbUpdateConcurrencyException)
                {
                    return new Result("Scores were modified by another process. Please reload and try again.");
                }
            }


            private static bool HasScoreChanged(decimal? existing, decimal? incoming)
            {
                if (!existing.HasValue && !incoming.HasValue)
                    return false;

                if (existing.HasValue != incoming.HasValue)
                    return true;

                return existing.Value != incoming.Value;
            }
        }
    }
}
