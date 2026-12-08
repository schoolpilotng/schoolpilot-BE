using JetBrains.Annotations;
using MediatR;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Logs;
using SchoolPilot.Data.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Feedback
{
    public static class CreateFeedback
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore] public Guid AccountId { get; set; }
            [JsonIgnore] public Guid UserId { get; set; }
            [JsonIgnore] public Guid? AffiliationId { get; set; }

            [Required] public FeedbackAndSupport Type { get; set; }

            [Required]
            [MaxLength(200)]
            public string Title { get; set; }

            [Required]
            [MaxLength(4000)]
            public string Description { get; set; }

            [MaxLength(500)]
            public string? PageUrl { get; set; }

            [MaxLength(50)]
            public string? Severity { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid FeedbackId { get; set; }
            public string Message { get; set; }

            public Result(string error) : base(error) { Message = error; }

            public Result(Guid feedbackId, string message) : base(HttpStatusCode.Created)
            {
                FeedbackId = feedbackId;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var feedback = new SupportAndFeedback
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    SubmittedByUserId = request.UserId,
                    SubmittedByAffiliationId = request.AffiliationId,
                    Type = request.Type,
                    Status = FeedbackStatus.New,
                    Title = request.Title.Trim(),
                    Description = request.Description.Trim(),
                    PageUrl = request.PageUrl,
                    Severity = request.Severity,
                    CreatedOn = DateTime.UtcNow,
                    IsDeprecated = false,
                };

                _context.SupportAndFeedbacks.Add(feedback);

                _context.ActivityLogs.Add(new ActivityLog
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    UserId = request.UserId,
                    DomainId = feedback.Id,
                    DomainType = ActivityDomainType.School,
                    EntityId = feedback.Id,
                    EntityType = ActivityEntityType.School,
                    ActionId = (int)ActivityLogSchoolAction.UpdateSchool,
                    EntityName = $"Feedback: {feedback.Title}",
                    ExtraDetails = $"Submitted {request.Type} feedback"
                });

                await _context.SaveChangesAsync(ct);

                Logger.Info("Feedback submitted. Id={Id}, Type={Type}, UserId={UserId}",
                    feedback.Id, request.Type, request.UserId);

                return new Result(feedback.Id, "Feedback submitted successfully.");
            }
        }
    }
}