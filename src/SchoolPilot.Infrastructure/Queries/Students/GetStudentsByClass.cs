

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Students
{
    public static class GetStudentsByClass
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid ClassId { get; set; }
        }

        public class StudentDto
        {
            public Guid StudentId { get; set; }
            public string Name { get; set; }
        }

        public class Result
        {
            public List<StudentDto> Students { get; set; } = new();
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
                if (request.ClassId == Guid.Empty)
                    return new Result { Message = "ClassId is required" };

                var students = await _context.Students
                    .Where(s => s.AccountId == request.AccountId &&
                                s.ClassRoomId == request.ClassId &&
                                !s.IsDeprecated)
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .Select(s => new StudentDto
                    {
                        StudentId = s.Id,
                        Name = s.LastName + " " + s.FirstName
                    })
                    .ToListAsync(ct);

                if (!students.Any())
                    return new Result { Message = "No students found in this class" };

                return new Result { Students = students };
            }
        }
    }
}
