using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Demo;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.DemoRequests
{
    public static class UpdateDemoRequestStatus
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [Required]
            public Guid DemoRequestId { get; set; }

            [Required]
            public DemoRequestStatus Status { get; set; }

            [MaxLength(2000)]
            public string? AdminNotes { get; set; }

            public Guid UserId { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public string Message { get; set; } = default!;
            public Result(HttpStatusCode status, string message) : base(status) { Message = message; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _db;

            public Handler(ReadWriteSchoolPilotContext db)
            {
                _db = db;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var entity = await _db.DemoRequests
                    .FirstOrDefaultAsync(d => d.Id == request.DemoRequestId, ct);

                if (entity == null)
                {
                    return new Result(HttpStatusCode.NotFound, "Demo request not found.");
                }

                entity.Status = request.Status;
                entity.AdminNotes = request.AdminNotes;
                entity.ModifiedOn = DateTime.UtcNow;

                if (request.Status == DemoRequestStatus.Contacted && entity.ContactedOn == null)
                {
                    entity.ContactedOn = DateTime.UtcNow;
                    entity.ContactedByUserId = request.UserId;
                }

                await _db.SaveChangesAsync(ct);

                Logger.Info("Demo request {Id} updated to {Status} by {User}",
                    entity.Id, request.Status, request.UserId);

                return new Result(HttpStatusCode.OK, "Updated.");
            }
        }
    }
}