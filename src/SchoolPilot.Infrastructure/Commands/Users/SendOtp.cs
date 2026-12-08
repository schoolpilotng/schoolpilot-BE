
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NLog;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Infrastructure.Helpers;
using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.Models;
using SchoolPilot.Mailing.print.Models;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class SendOtp
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [Required, EmailAddress]
            public string Email { get; set; } = default!;

            [Required]
            public OtpPurpose Purpose { get; set; }

            public string? RequestedFromIp { get; set; }
        }

        public class Result
        {
            public bool Success { get; set; }
            public HttpStatusCode Status { get; set; }
            public string Message { get; set; } = default!;
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _db;
            private readonly IEmailService _emailService;
            private readonly IOtpHelper _otpHelper;
            private readonly IConfiguration _config;

            public Handler(
                ReadWriteSchoolPilotContext db, IEmailService emailService, IConfiguration config, IOtpHelper otpHelper)
            {
                _db = db;
                _emailService = emailService;
                _config = config;
                _otpHelper = otpHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var genericResponse = new Result
                {
                    Success = true,
                    Status = HttpStatusCode.OK,
                    Message = "If that email is registered, a code has been sent."
                };

                try
                {
                    var email = request.Email.Trim().ToLowerInvariant();

                    var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeprecated, ct);

                    if (user is null)
                    {
                        Logger.Info("OTP requested for unknown email {Email}, purpose {Purpose}", email, request.Purpose);
                        return genericResponse;
                    }

                    var windowStart = DateTime.UtcNow.AddMinutes(-_config.GetValue<int>("Otp:SendWindowMinutes", 15));
                    var maxSends = _config.GetValue<int>("Otp:MaxSendsPerWindow", 3);

                    var recentCount = await _db.OtpCodes
                        .CountAsync(o => o.UserId == user.Id
                                      && o.Purpose == request.Purpose
                                      && o.CreatedOn >= windowStart, ct);

                    if (recentCount >= maxSends)
                    {
                        Logger.Warn("OTP rate limit hit for UserId {UserId}, purpose {Purpose}",
                            user.Id, request.Purpose);
                        return new Result
                        {
                            Success = false,
                            Status = HttpStatusCode.TooManyRequests,
                            Message = "Too many requests. Please wait a few minutes and try again."
                        };
                    }

                    var previous = await _db.OtpCodes
                        .Where(o => o.UserId == user.Id
                                 && o.Purpose == request.Purpose
                                 && !o.IsUsed)
                        .ToListAsync(ct);
                    foreach (var p in previous) p.IsUsed = true;

                    var code = _otpHelper.GenerateCode();
                    var secret = _config["Otp:HashSecret"]
                        ?? throw new InvalidOperationException("Otp:HashSecret is not configured.");

                    _db.OtpCodes.Add(new OtpCode
                    {
                        UserId = user.Id,
                        CodeHash = _otpHelper.Hash(code, secret),
                        Purpose = request.Purpose,
                        ExpiryTime = DateTime.UtcNow.AddMinutes(_config.GetValue<int>("Otp:ValidityMinutes", 10)),
                        IsUsed = false,
                        AttemptCount = 0,
                        RequestedFromIp = request.RequestedFromIp
                    });

                    await _db.SaveChangesAsync(ct);

                    // Send the email. If this fails, the OTP row still exists but
                    // expires shortly — acceptable for security, user retries.
                    var emailRequest = new Email
                    {
                        To = new List<string> { user.Email },
                        Cc = new List<string>(),
                        Bcc = new List<string>(),
                        Subject = request.Purpose == OtpPurpose.PasswordReset 
                        ? "Your SchoolPilot password reset code" 
                        : "Verify your SchoolPilot email",
                        TemplateName = "OtpCode",
                        Model = new OtpCodeModel
                        {
                            Code = code,
                            ExpiryMinutes = _config.GetValue<int>("Otp:ValidityMinutes", 10),
                            Purpose = request.Purpose.ToString(),
                            UserName = user.FirstName,
                            SupportEmail = "support@schoolpilot.app"
                        }
                    };

                    await _emailService.SendEmailAsync(emailRequest);

                    Logger.Info("OTP sent to UserId {UserId}, purpose {Purpose}", user.Id, request.Purpose);

                    return genericResponse;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to send OTP to {Email}", request.Email);
                    return new Result
                    {
                        Success = false,
                        Status = HttpStatusCode.InternalServerError,
                        Message = "Something went wrong. Please try again."
                    };
                }
            }
        }
    }
}
