

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Students;

namespace SchoolPilot.Infrastructure.Commands.Students
{
    public static class BulkUpsertStudentAffectiveSkills
    {
        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }

            public List<StudentAffectiveSkillEntry> Students { get; set; } = new();
        }

        public class StudentAffectiveSkillEntry
        {
            public Guid StudentId { get; set; }
            public ConductRating? Conduct { get; set; }
            public AttitudeRating? Attitude { get; set; }
            public InterestRating? Interest { get; set; }
        }

        public class Result
        {
            public int Created { get; set; }
            public int Updated { get; set; }
            public int Total { get; set; }

            public List<Guid> InvalidStudentIds { get; set; } = new();
            public string Message { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                if (request.Students == null || !request.Students.Any())
                    return new Result { Message = "No students provided" };

                var entries = request.Students
                    .GroupBy(x => x.StudentId)
                    .Select(g => g.Last())
                    .ToList();

                var studentIds = entries.Select(x => x.StudentId).ToList();

                var validStudentIds = await _context.Students
                    .Where(s => s.AccountId == request.AccountId &&
                                studentIds.Contains(s.Id) &&
                                !s.IsDeprecated)
                    .Select(s => s.Id)
                    .ToListAsync(ct);

                var invalidIds = studentIds.Except(validStudentIds).ToList();

                var existing = await _context.StudentAffectiveSkills
                    .Where(x => x.AccountId == request.AccountId &&
                                validStudentIds.Contains(x.StudentId))
                    .ToListAsync(ct);

                var lookup = existing.ToDictionary(x => x.StudentId);

                int created = 0, updated = 0;
                var now = DateTime.UtcNow;

                foreach (var entry in entries)
                {
                    if (!validStudentIds.Contains(entry.StudentId))
                        continue;        

                    if (!lookup.TryGetValue(entry.StudentId, out var entity))
                    {
                        entity = new StudentAffectiveSkill
                        {
                            Id = Guid.NewGuid(),
                            AccountId = request.AccountId,
                            StudentId = entry.StudentId,
                            CreatedOn = now
                        };
                        _context.StudentAffectiveSkills.Add(entity);
                        created++;
                    }
                    else
                    {
                        updated++;
                    }

                    entity.Conduct = entry.Conduct;
                    entity.Attitude = entry.Attitude;
                    entity.Interest = entry.Interest;

                    entity.ModifiedOn = now;
                }

                await _context.SaveChangesAsync(ct);

                return new Result
                {
                    Created = created,
                    Updated = updated,
                    Total = created + updated,
                    InvalidStudentIds = invalidIds
                };
            }
        }
    }
}
