

//using MediatR;
//using Microsoft.EntityFrameworkCore;
//using Newtonsoft.Json;
//using SchoolPilot.Business.BasicResults;
//using SchoolPilot.Data.Context;
//using SchoolPilot.Data.Entities.Schools;
//using SchoolPilot.Data.Helpers;
//using System.Net;

//namespace SchoolPilot.Infrastructure.Commands.School
//{
//    public static class AssignTeacherToSubjectClass
//    {
//        public class Request : IRequest<Result>
//        {
//            [JsonIgnore] 
//            public Guid AccountId { get; set; }

//            public Guid SubjectId { get; set; }

//            public List<TeacherAssignmentModel> Assignments { get; set; }
//        }

//        public class TeacherAssignmentModel
//        {
//            public Guid ClassId { get; set; }
//            public Guid UserAffiliationId { get; set; }
//        }

//        public class Result : BasicActionResult
//        {
//            public Result(string message) : base(message) { }
//            public Result(HttpStatusCode status) : base(status) { }
//            public Result() : base(HttpStatusCode.OK) { }
//        }

//        public class Handler : IRequestHandler<Request, Result>
//        {
//            private readonly ReadWriteSchoolPilotContext _context;

//            public Handler(ReadWriteSchoolPilotContext context)
//            {
//                _context = context;
//            }

//            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
//            {
//                var subjectExists = await _context.Subjects
//                    .AnyAsync(s => s.Id == request.SubjectId && s.AccountId == request.AccountId, cancellationToken);

//                if (!subjectExists)
//                    return new Result("Subject not found");

//                foreach (var a in request.Assignments)
//                {
//                    var entry = new SubjectClassTeacher
//                    {
//                        Id = SequentialGuid.Create(),
//                        AccountId = request.AccountId,
//                        SubjectId = request.SubjectId,
//                        ClassId = a.ClassId,
//                        UserAffiliationId = a.UserAffiliationId,
//                    };

//                    await _context.SubjectClassTeachers.AddAsync(entry, cancellationToken);
//                }

//                await _context.SaveChangesAsync(cancellationToken);

//                return new Result("Teacher(s) assigned successfully");
//            }
//        }
//    }
//}
 