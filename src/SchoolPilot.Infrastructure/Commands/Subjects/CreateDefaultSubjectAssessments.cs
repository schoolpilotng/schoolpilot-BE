

using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Attributes;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Commands.Subjects
{
    public static class CreateDefaultSubjectAssessments
    {
        public class Command : IRequest<Result>
        {
            public Guid AccountId { get; set; }
        }

        public class Result
        {
            public bool Success { get; set; }
            public string ErrorMessage { get; set; }
        }

        public class Handler : IRequestHandler<Command, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Command message, CancellationToken cancellationToken)
            {
                var result = new Result();

                var existingAssessments = await _context.SubjectAssessments
                        .Where(x => x.AccountId == message.AccountId)
                        .ToListAsync(cancellationToken);

                var assessmentsToAdd = new List<SubjectAssessment>();

                foreach (AcademicSubjects subject in Enum.GetValues(typeof(AcademicSubjects)))
                {
                    foreach (AssessmentType assessmentType in Enum.GetValues(typeof(AssessmentType)))
                    {
                        var exists = existingAssessments.Any(x =>
                            x.Subject == subject &&
                            x.Type == assessmentType);

                        if (exists)
                            continue;

                        assessmentsToAdd.Add(new SubjectAssessment
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = message.AccountId,
                            Subject = subject,
                            Type = assessmentType,
                            Name = GetDefaultAssessmentName(assessmentType),
                            Order = GetDefaultOrder(assessmentType),
                            IsLocked = false,
                            CreatedOn = DateTime.UtcNow
                        });
                    }
                }

                if (assessmentsToAdd.Any())
                {
                    _context.SubjectAssessments.AddRange(assessmentsToAdd);
                }

                try
                {
                    if(await _context.SaveChangesAsync() > 0)
                    {
                        result.Success = true;
                        return result;
                    }
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ErrorMessage = ex.Message;
                    return result;
                }

                result.Success = false;
                result.ErrorMessage = "No new assessments were created.";
                return result;

            }

            private static string GetDefaultAssessmentName(AssessmentType type)
            {
                return type switch
                {
                    AssessmentType.Test => "Test Scores",
                    AssessmentType.Exam => "Exam Scores",
                    _ => type.ToString()
                };
            }

            private static int GetDefaultOrder(AssessmentType type)
            {
                return type switch
                {
                    AssessmentType.Test => 1,
                    AssessmentType.Exam => 2,
                    _ => 99
                };
            }
        }
    }
}
