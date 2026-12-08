

using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Remarks
{
    public static class GetRemarkSystemByClass
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid ClassId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<GradeBoundaryDto> Grades { get; set; } = new();

            public Result() : base(HttpStatusCode.OK) { }
            public Result(string message) : base(message) { }
        }

        public class GradeBoundaryDto
        {
            public Guid? Id { get; set; }
            public decimal LowerBound { get; set; }
            public decimal UpperBound { get; set; }
            public string? Descriptor { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Query request, CancellationToken cancellationToken)
            {
                var gradingSystem = await _context.RemarkSystems
                    .AsNoTracking()
                    .Include(g => g.RemarkBoundaries)
                    .FirstOrDefaultAsync(g =>
                        g.AccountId == request.AccountId &&
                        g.ClassId == request.ClassId,
                        cancellationToken);

                if (gradingSystem == null)
                    return new Result("No Remark system configured for this class.");

                return new Result
                {
                    Grades = gradingSystem.RemarkBoundaries
                        .OrderByDescending(g => g.UpperBound)
                        .Select(g => new GradeBoundaryDto
                        {
                            Id = g.Id,
                            LowerBound = g.LowerBound,
                            UpperBound = g.UpperBound,
                            Descriptor = g.Descriptor
                        })
                        .ToList()
                };
            }
        }
    }
}
