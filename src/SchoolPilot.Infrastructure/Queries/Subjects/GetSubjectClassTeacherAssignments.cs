

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Subjects
{
    public static class GetSubjectTeacherAssignments
    {
        public class Request : IRequest<List<Result>>
        {
            public Guid AccountId { get; set; }
        }


        public class Result
        {
            public string SubjectName { get; set; }
            public List<TeacherModel> Teachers { get; set; } = new();
        }

        public class TeacherModel
        {
            public string TeacherName { get; set; }
            public List<string> Classes { get; set; } = new();
        }

        public class Handler : IRequestHandler<Request, List<Result>>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<List<Result>> Handle(Request request, CancellationToken cancellationToken)
            {
                var data = await
                    (from sct in _context.SubjectClassTeachers
                     join subject in _context.Subjects
                        on sct.SubjectId equals subject.Id
                     join userAff in _context.UserAffiliations
                        on sct.UserAffiliationId equals userAff.Id
                     join classroom in _context.Classes
                        on sct.ClassId equals classroom.Id
                     where sct.AccountId == request.AccountId
                     select new
                     {
                         SubjectName = subject.Subject,
                         TeacherFirstName = userAff.User.FirstName,
                         TeacherLastName = userAff.User.LastName,
                         Class = classroom.ClassName,
                     })
                    .ToListAsync(cancellationToken);

                foreach (var item in data)
                {
                    var sub = item.SubjectName.GetEnumDescription();
                }

                var result = data
                    .GroupBy(x => x.SubjectName.GetEnumDescription())
                    .Select(subjectGroup => new Result
                    {
                        SubjectName = subjectGroup.Key,
                        Teachers = subjectGroup
                            .GroupBy(x => new { x.TeacherFirstName, x.TeacherLastName })
                            .Select(teacherGroup => new TeacherModel
                            {
                                TeacherName = $"{teacherGroup.Key.TeacherLastName}, {teacherGroup.Key.TeacherFirstName}",
                                Classes = teacherGroup
                                    .Select(x => x.Class)
                                    .Distinct()
                                    .ToList()
                            })
                            .ToList()
                    })
                    .ToList();

                return result;
            }
        }
    }
}
