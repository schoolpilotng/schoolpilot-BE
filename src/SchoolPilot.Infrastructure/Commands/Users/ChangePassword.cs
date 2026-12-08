using JetBrains.Annotations;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NLog;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Infrastructure.Helpers;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class ChangePassword
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            // Optional — used only by the OTP reset flow.
            // The forced-change flow (first-login) does not send it.
            public string? Email { get; set; }

            [Required, MinLength(8), MaxLength(128)]
            public string NewPassword { get; set; } = default!;

            // Used by the "logged-in, knows current password" flow.
            public string? CurrentPassword { get; set; }

            // Used by the OTP flow.
            public string? ResetToken { get; set; }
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
            private readonly IPasswordHasher _passwordHasher;
            private readonly IHttpContextAccessor _httpContextAccessor;
            private readonly IConfiguration _config;
            private readonly IOtpHelper _otpHelper;

            public Handler(
                ReadWriteSchoolPilotContext db,
                IPasswordHasher passwordHasher,
                IHttpContextAccessor httpContextAccessor,
                IConfiguration config,
                IOtpHelper otpHelper)
            {
                _db = db;
                _passwordHasher = passwordHasher;
                _httpContextAccessor = httpContextAccessor;
                _config = config;
                _otpHelper = otpHelper;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                try
                {
                    var hasResetToken = !string.IsNullOrWhiteSpace(request.ResetToken);
                    var hasCurrentPassword = !string.IsNullOrWhiteSpace(request.CurrentPassword);
                    var hasEmail = !string.IsNullOrWhiteSpace(request.Email);

                    User? user;

                    // ── Path 1: Forced change from first login ──────────────────
                    // No email, no reset token, no current password. This path
                    // is only allowed when the JWT carries
                    // must_change_password = true. The user is identified from
                    // the JWT claims.
                    if (!hasResetToken && !hasCurrentPassword && !hasEmail)
                    {
                        var httpUser = _httpContextAccessor.HttpContext?.User;

                        if (httpUser?.Identity?.IsAuthenticated != true)
                        {
                            return Fail(
                                HttpStatusCode.Unauthorized,
                                "Your session has expired. Please sign in again.");
                        }

                        var mustChangeClaim = httpUser
                            .FindFirst("must_change_password")?.Value;

                        if (!string.Equals(mustChangeClaim, "true", StringComparison.OrdinalIgnoreCase))
                        {
                            return Fail(
                                HttpStatusCode.BadRequest,
                                "Your current password is required to make this change.");
                        }

                        // TokenService emits both nameid and ClaimTypes.NameIdentifier
                        // with the user's real Guid. Try both.
                        var userIdString =
                            httpUser.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? httpUser.FindFirst(JwtRegisteredClaimNames.NameId)?.Value
                            ?? httpUser.FindFirst("nameid")?.Value;

                        if (!Guid.TryParse(userIdString, out var userId))
                        {
                            return Fail(
                                HttpStatusCode.Unauthorized,
                                "We couldn't identify your account. Please sign in again.");
                        }

                        user = await _db.Users
                            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeprecated, ct);

                        if (user is null)
                        {
                            return Fail(
                                HttpStatusCode.Unauthorized,
                                "We couldn't identify your account. Please sign in again.");
                        }
                    }
                    else
                    {
                        // ── Paths 2 & 3: Email-based flows (OTP reset, current-password) ──
                        if (!hasEmail)
                        {
                            return Fail(
                                HttpStatusCode.BadRequest,
                                "Email is required for this request.");
                        }

                        var email = request.Email!.Trim().ToLowerInvariant();
                        user = await _db.Users
                            .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeprecated, ct);

                        if (user is null)
                        {
                            return Fail(
                                HttpStatusCode.BadRequest,
                                "Invalid request. Please check your details and try again.");
                        }

                        if (!hasResetToken && !hasCurrentPassword)
                        {
                            return Fail(
                                HttpStatusCode.BadRequest,
                                "Either a reset token or your current password is required.");
                        }

                        if (hasResetToken)
                        {
                            var secret = _config["Otp:HashSecret"]
                                ?? throw new InvalidOperationException("Otp:HashSecret is not configured.");
                            var tokenHash = _otpHelper.Hash(request.ResetToken!, secret);

                            var token = await _db.PasswordResetTokens
                                .Where(t => t.UserId == user.Id
                                         && t.TokenHash == tokenHash
                                         && !t.IsUsed
                                         && t.ExpiryTime > DateTime.UtcNow)
                                .OrderByDescending(t => t.CreatedOn)
                                .FirstOrDefaultAsync(ct);

                            if (token is null)
                            {
                                return Fail(
                                    HttpStatusCode.BadRequest,
                                    "Invalid or expired reset token. Please request a new code.");
                            }

                            token.IsUsed = true;
                        }
                        else if (!_passwordHasher.VerifyPassword(user.Password, request.CurrentPassword!))
                        {
                            Logger.Warn(
                                "Change-password failed: wrong current password for UserId {UserId}",
                                user.Id);
                            return Fail(
                                HttpStatusCode.BadRequest,
                                "Your current password is incorrect.");
                        }
                    }

                    // ── Common tail ─────────────────────────────────────────────
                    if (_passwordHasher.VerifyPassword(user.Password, request.NewPassword))
                    {
                        return Fail(
                            HttpStatusCode.BadRequest,
                            "New password must be different from your current password.");
                    }

                    user.Password = _passwordHasher.HashPassword(request.NewPassword);
                    user.MustChangePassword = false;

                    var refreshTokens = await _db.RefreshTokens
                        .Where(t => t.UserId == user.Id && !t.IsRevoked)
                        .ToListAsync(ct);
                    foreach (var rt in refreshTokens) rt.IsRevoked = true;

                    var remainingOtps = await _db.OtpCodes
                        .Where(o => o.UserId == user.Id && !o.IsUsed)
                        .ToListAsync(ct);
                    foreach (var o in remainingOtps) o.IsUsed = true;

                    await _db.SaveChangesAsync(ct);

                    Logger.Info("Password changed for UserId {UserId}", user.Id);

                    return new Result
                    {
                        Success = true,
                        Status = HttpStatusCode.OK,
                        Message = "Password updated successfully. Please sign in again."
                    };
                }
                catch (Exception ex)
                {
                    // Do NOT log request.Email in the message — it can be null.
                    Logger.Error(ex, "Change-password failed");
                    return new Result
                    {
                        Success = false,
                        Status = HttpStatusCode.InternalServerError,
                        Message = "Something went wrong. Please try again."
                    };
                }
            }

            private static Result Fail(HttpStatusCode status, string message) => new()
            {
                Success = false,
                Status = status,
                Message = message
            };
        }
    }
}