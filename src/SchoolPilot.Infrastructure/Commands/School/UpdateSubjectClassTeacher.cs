

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class UpdateSubjectClassTeacher
    {
        public class Request : IRequest<Result>
        {
            public Guid RecordId { get; set; }
            public Guid TeacherId { get; set; }
            public int FullMarkObtainable { get; set; }
            public int PassMark { get; set; }
            public bool IsPrerequisiteToPass { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Result(string msg) : base(msg) { }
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
                var record = await _context.SubjectClassTeachers
                    .FirstOrDefaultAsync(x => x.Id == request.RecordId, cancellationToken);

                if (record == null)
                    return new Result("Assignment not found");

                record.UserAffiliationId = request.TeacherId;
                record.FullMarkObtainable = request.FullMarkObtainable;
                record.PassMark = request.PassMark;
                record.IsPrerequisiteToPass = request.IsPrerequisiteToPass;

                await _context.SaveChangesAsync(cancellationToken);

                return new Result("Assignment updated successfully");
            }
        }
    }
}
