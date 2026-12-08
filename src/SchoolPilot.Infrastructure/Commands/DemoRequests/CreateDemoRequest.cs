using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Demo;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.Models;
using SchoolPilot.Mailing.print.Models;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.DemoRequests
{
    public static class CreateDemoRequest
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [Required, MaxLength(200)]
            public string SchoolName { get; set; } = default!;

            [Required, MaxLength(150)]
            public string ContactName { get; set; } = default!;

            [Required, EmailAddress, MaxLength(200)]
            public string Email { get; set; } = default!;

            [MaxLength(30)]
            public string? Phone { get; set; }

            [Required]
            [EnumDataType(typeof(SchoolCategory))]
            public SchoolCategory SchoolCategory { get; set; }

            [Required, MaxLength(80)]
            public string SchoolSize { get; set; } = default!;

            [MaxLength(80)]
            public string? PreferredTime { get; set; }

            [MaxLength(2000)]
            public string? Message { get; set; }

            public string? RequestedFromIp { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public Guid DemoRequestId { get; set; }
            public string Message { get; set; } = default!;

            public Result(HttpStatusCode status, string message) : base(status)
            {
                Message = message;
            }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _db;
            private readonly IEmailService _emailService;

            public Handler(ReadWriteSchoolPilotContext db, IEmailService emailService)
            {
                _db = db;
                _emailService = emailService;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                try
                {
                    if (!Enum.IsDefined(typeof(SchoolCategory), request.SchoolCategory))
                    {
                        return new Result(
                            HttpStatusCode.BadRequest,
                            "Please select a valid school category.");
                    }

                    var email = request.Email.Trim().ToLowerInvariant();

                    var recentCutoff = DateTime.UtcNow.AddMinutes(-5);
                    var duplicate = await _db.DemoRequests
                        .AnyAsync(d => d.Email == email && d.CreatedOn >= recentCutoff, ct);

                    if (duplicate)
                    {
                        return new Result(
                            HttpStatusCode.TooManyRequests,
                            "We've already received a request from this email. Please wait a moment before submitting again.");
                    }

                    var entity = new DemoRequest
                    {
                        Id = SequentialGuid.Create(),
                        SchoolName = request.SchoolName.Trim(),
                        ContactName = request.ContactName.Trim(),
                        Email = email,
                        Phone = request.Phone?.Trim(),
                        SchoolCategory = request.SchoolCategory,
                        SchoolSize = request.SchoolSize.Trim(),
                        PreferredTime = request.PreferredTime?.Trim(),
                        Message = request.Message?.Trim(),
                        Status = DemoRequestStatus.New,
                    };

                    _db.DemoRequests.Add(entity);
                    await _db.SaveChangesAsync(ct);

                    Logger.Info("Demo request created for {Email}, school {School}, category {Category}, ip {Ip}",
                        email, entity.SchoolName, entity.SchoolCategory, request.RequestedFromIp);

                    try
                    {
                        var adminEmail = new Email
                        {
                            To = new List<string> { "martinchukwuemeka67@gmail.com" },
                            Subject = $"New demo request — {entity.SchoolName}",
                            TemplateName = "DemoRequestReceived",
                            Model = new DemoRequestEmailModel
                            {
                                SchoolName = entity.SchoolName,
                                ContactName = entity.ContactName,
                                Email = entity.Email,
                                Phone = entity.Phone ?? "",
                                SchoolCategoryName = entity.SchoolCategory.GetEnumDescription(),
                                SchoolSize = entity.SchoolSize,
                                PreferredTime = entity.PreferredTime ?? "",
                                Message = entity.Message ?? "",
                                SubmittedAt = entity.CreatedOn?.ToString("dd MMM yyyy, HH:mm 'UTC'") ?? "",
                            }
                        };
                        await _emailService.SendEmailAsync(adminEmail);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "Failed to send demo-request notification email");
                    }

                    return new Result(
                        HttpStatusCode.Created,
                        "Thanks — we've received your request and will be in touch within one business day.")
                    {
                        DemoRequestId = entity.Id,
                    };
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to create demo request");
                    return new Result(
                        HttpStatusCode.InternalServerError,
                        "Something went wrong. Please try again.");
                }
            }
        }
    }
}