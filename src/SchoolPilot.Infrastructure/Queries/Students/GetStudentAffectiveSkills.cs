
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Students
{
    public static class GetStudentAffectiveSkills
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid ClassId { get; set; }
        }

        public class StudentAffectiveSkillDto
        {
            public Guid StudentId { get; set; }
            public string Name { get; set; }
            public ConductRating? Conduct { get; set; }
            public AttitudeRating? Attitude { get; set; }
            public InterestRating? Interest { get; set; }
        }

        public class Result
        {
            public List<StudentAffectiveSkillDto> Students { get; set; } = new();
            public string Message { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var students = await _context.Students
                    .Where(s => s.AccountId == request.AccountId &&
                                s.ClassRoomId == request.ClassId &&
                                !s.IsDeprecated)
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .Select(s => new
                    {
                        s.Id,
                        Name = s.LastName + " " + s.FirstName
                    })
                    .ToListAsync(ct);

                if (!students.Any())
                    return new Result { Message = "No students in this class" };

                var studentIds = students.Select(s => s.Id).ToList();

                var existing = await _context.StudentAffectiveSkills
                    .Where(x => x.AccountId == request.AccountId &&
                                studentIds.Contains(x.StudentId))
                    .Select(x => new
                    {
                        x.StudentId,
                        x.Conduct,
                        x.Attitude,
                        x.Interest
                    })
                    .ToListAsync(ct);

                var lookup = existing.ToDictionary(x => x.StudentId);

                var list = students.Select(s =>
                {
                    lookup.TryGetValue(s.Id, out var skill);
                    return new StudentAffectiveSkillDto
                    {
                        StudentId = s.Id,
                        Name = s.Name,
                        Conduct = skill?.Conduct,
                        Attitude = skill?.Attitude,
                        Interest = skill?.Interest
                    };
                }).ToList();

                return new Result { Students = list };
            }
        }
    }
}
