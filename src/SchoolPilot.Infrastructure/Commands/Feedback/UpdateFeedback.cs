using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Feedback
{
    public static class UpdateFeedback
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore] 
            public Guid FeedbackId { get; set; }
            [JsonIgnore] 
            public Guid UserId { get; set; }

            [Required]
            public FeedbackStatus Status { get; set; }

            [MaxLength(4000)]
            public string? PublicReply { get; set; }

            [MaxLength(4000)]
            public string? InternalNotes { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid FeedbackId { get; set; }
            public FeedbackStatus Status { get; set; }
            public string Message { get; set; }

            public Result(string error) : base(error) { Message = error; }

            public Result(Guid feedbackId, FeedbackStatus status, string message)
                : base(HttpStatusCode.OK)
            {
                FeedbackId = feedbackId;
                Status = status;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var feedback = await _context.SupportAndFeedbacks
                    .FirstOrDefaultAsync(f => f.Id == request.FeedbackId
                        && !f.IsDeprecated, ct);

                if (feedback == null)
                    return new Result("Feedback not found.");

                var oldStatus = feedback.Status;
                var becameResolved = request.Status == FeedbackStatus.Resolved
                    && oldStatus != FeedbackStatus.Resolved;

                feedback.Status = request.Status;
                feedback.PublicReply = string.IsNullOrWhiteSpace(request.PublicReply)
                    ? feedback.PublicReply           
                    : request.PublicReply.Trim();
                feedback.InternalNotes = string.IsNullOrWhiteSpace(request.InternalNotes)
                    ? feedback.InternalNotes
                    : request.InternalNotes.Trim();
                feedback.ModifiedOn = DateTime.UtcNow;

                if (becameResolved)
                {
                    feedback.ResolvedOn = DateTime.UtcNow;
                    feedback.ResolvedByUserId = request.UserId;
                }

                await _context.SaveChangesAsync(ct);

                Logger.Info(
                    "Feedback {Id} updated. Status: {Old} -> {New}. By: {UserId}",
                    feedback.Id, oldStatus, request.Status, request.UserId);

                return new Result(
                    feedback.Id,
                    feedback.Status,
                    "Feedback updated successfully.");
            }
        }
    }
}