

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Remarks;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Remarks
{
    public static class SaveRemarkSystem
    {
        public class Command : IRequest<Result>
        {
            public Guid AccountId { get; set; }

            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }
            public List<RemarkBoundaryDto> Remarks { get; set; } = new();
        }

        public class RemarkBoundaryDto
        {
            public Guid? Id { get; set; }
            public decimal LowerBound { get; set; }
            public decimal UpperBound { get; set; }
            public string? Descriptor { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Result() : base(HttpStatusCode.OK) { }
            public Result(string message) : base(message) { }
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
                if (!request.Remarks.Any())
                    return new Result("system must contain at least one remark.");

                var ordered = request.Remarks
                    .OrderBy(g => g.LowerBound)
                    .ToList();

                for (int i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].LowerBound <= ordered[i - 1].UpperBound)
                        return new Result("Remark boundaries must not overlap.");
                }

                var remarkSystem = await _context.RemarkSystems
                    .Include(g => g.RemarkBoundaries)
                    .FirstOrDefaultAsync(g =>
                        g.AccountId == request.AccountId &&
                        g.ClassId == request.ClassId,
                        cancellationToken);

                if (remarkSystem == null)
                {
                    remarkSystem = new RemarkSystem
                    {
                        Id = SequentialGuid.Create(),
                        AccountId = request.AccountId,
                        ClassId = request.ClassId
                    };

                    _context.RemarkSystems.Add(remarkSystem);
                }

                foreach (var incoming in request.Remarks)
                {
                    if (incoming.Id.HasValue)
                    {
                        var existing = await _context.RemarkBoundaries
                            .FirstOrDefaultAsync(g =>
                                g.Id == incoming.Id.Value &&
                                g.RemarkSystemId == remarkSystem.Id,
                                cancellationToken);

                        if (existing == null)
                            continue;     

                        existing.LowerBound = incoming.LowerBound;
                        existing.UpperBound = incoming.UpperBound;
                        existing.Descriptor = incoming.Descriptor;
                    }
                    else
                    {
                        remarkSystem.RemarkBoundaries.Add(new RemarkBoundary
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            RemarkSystemId = remarkSystem.Id,
                            LowerBound = incoming.LowerBound,
                            UpperBound = incoming.UpperBound,
                            Descriptor = incoming.Descriptor
                        });
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return new Result();
            }
        }
    }
}
