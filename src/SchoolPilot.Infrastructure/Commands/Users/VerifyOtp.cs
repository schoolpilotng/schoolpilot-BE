

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NLog;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class VerifyOtp
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [Required, EmailAddress]
            public string Email { get; set; } = default!;

            [Required, StringLength(6, MinimumLength = 6)]
            public string Code { get; set; } = default!;

            [Required]
            public OtpPurpose Purpose { get; set; }
        }

        public class Result
        {
            public bool Success { get; set; }
            public HttpStatusCode Status { get; set; }
            public string Message { get; set; } = default!;
            public string? ResetToken { get; set; }
            public DateTime? ResetTokenExpiresAt { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _db;
            private readonly IConfiguration _config;
            public readonly IOtpHelper _otpHelper;

            public Handler(ReadWriteSchoolPilotContext db, IConfiguration config, IOtpHelper otpHelper)
            {
                _db = db;
                _config = config;
                _otpHelper = otpHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var invalid = new Result
                {
                    Success = false,
                    Status = HttpStatusCode.BadRequest,
                    Message = "Invalid or expired code."
                };

                try
                {
                    var email = request.Email.Trim().ToLowerInvariant();
                    var user = await _db.Users
                        .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeprecated, ct);

                    if (user is null) return invalid;

                    var secret = _config["Otp:HashSecret"]
                        ?? throw new InvalidOperationException("Otp:HashSecret is not configured.");
                    var maxAttempts = _config.GetValue<int>("Otp:MaxAttempts", 5);

                    var otp = await _db.OtpCodes
                        .Where(o => o.UserId == user.Id
                                 && o.Purpose == request.Purpose
                                 && !o.IsUsed
                                 && o.ExpiryTime > DateTime.UtcNow)
                        .OrderByDescending(o => o.CreatedOn)
                        .FirstOrDefaultAsync(ct);

                    if (otp is null) return invalid;

                    if (otp.AttemptCount >= maxAttempts)
                    {
                        otp.IsUsed = true;   
                        await _db.SaveChangesAsync(ct);
                        Logger.Warn("OTP max attempts exceeded for UserId {UserId}", user.Id);
                        return invalid;
                    }

                    if (!_otpHelper.Verify(request.Code, otp.CodeHash, secret))
                    {
                        otp.AttemptCount++;
                        await _db.SaveChangesAsync(ct);
                        Logger.Warn("Incorrect OTP for UserId {UserId}, attempt {Attempt}",
                            user.Id, otp.AttemptCount);
                        return invalid;
                    }

                    otp.IsUsed = true;

                    var resetToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                    var resetTokenHash = _otpHelper.Hash(resetToken, secret);
                    var resetExpiry = DateTime.UtcNow.AddMinutes(
                        _config.GetValue<int>("Otp:ResetTokenValidityMinutes", 5));

                    _db.PasswordResetTokens.Add(new PasswordResetToken
                    {
                        UserId = user.Id,
                        TokenHash = resetTokenHash,
                        ExpiryTime = resetExpiry,
                        IsUsed = false,
                        Purpose = request.Purpose
                    });

                    await _db.SaveChangesAsync(ct);

                    return new Result
                    {
                        Success = true,
                        Status = HttpStatusCode.OK,
                        Message = "Code verified.",
                        ResetToken = resetToken,
                        ResetTokenExpiresAt = resetExpiry
                    };
                }

                catch (Exception ex)
                {
                    Logger.Error(ex, "OTP verification failed for {Email}", request.Email);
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
