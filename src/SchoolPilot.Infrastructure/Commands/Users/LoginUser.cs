using MediatR;
using JetBrains.Annotations;
using System.ComponentModel.DataAnnotations;
using SchoolPilot.Data.Context;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using System.Net;
using SchoolPilot.Infrastructure.Interfaces;
using Microsoft.Extensions.Configuration;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using NLog;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class LoginUser
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [Required]
            public string Email { get; set; }

            [Required]
            public string Password { get; set; }
        }

        public class Result : IActionResult
        {
            public bool Success { get; set; }
            public HttpStatusCode Status { get; set; }
            public string Message { get; set; }
            public string AccessToken { get; set; }
            public string? TokenType { get; set; }
            public DateTime ExpiresIn { get; set; }
            public string RefreshToken { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;
            private readonly ITokenService _tokenService;
            private readonly IConfiguration _configuration;
            private readonly IPasswordHasher _passwordHasher;

            public Handler(
                ReadWriteSchoolPilotContext readWriteContext,
                ITokenService tokenService,
                IConfiguration configuration,
                IPasswordHasher passwordHasher)
            {
                _readWriteContext = readWriteContext;
                _tokenService = tokenService;
                _configuration = configuration;
                _passwordHasher = passwordHasher;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                    {
                        return new Result
                        {
                            Success = false,
                            Status = HttpStatusCode.BadRequest,
                            Message = "Email and password are required"
                        };
                    }

                    var normalizedEmail = request.Email.Trim();

                    var user = await _readWriteContext.Users
                        .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

                    if (user == null)
                    {
                        Logger.Warn("Login attempt with unknown email: {Email}", normalizedEmail);

                        return new Result
                        {
                            Success = false,
                            Status = HttpStatusCode.Unauthorized,
                            Message = "Invalid credentials. Please check your email and password."
                        };
                    }

                    if (user.IsDeprecated)
                    {
                        Logger.Warn("Login attempt for deprecated user. Email: {Email}, UserId: {UserId}",
                            normalizedEmail, user.Id);

                        return new Result
                        {
                            Success = false,
                            Status = HttpStatusCode.Unauthorized,
                            Message = "Invalid credentials. Please check your email and password."
                        };
                    }

                    if (!_passwordHasher.VerifyPassword(user.Password, request.Password))
                    {
                        Logger.Warn("Failed password check for {Email}", normalizedEmail);

                        return new Result
                        {
                            Success = false,
                            Status = HttpStatusCode.Unauthorized,
                            Message = "Invalid credentials. Please check your email and password."
                        };
                    }

                    if (user.LoginId == null || user.LoginId == Guid.Empty)
                    {
                        user.LoginId = SequentialGuid.Create();
                    }

                    user.LastValidated = DateTime.UtcNow;

                    var token = await _tokenService.GenerateToken(user);
                    var refreshToken = _tokenService.GenerateRefreshToken();

                    var existingRefreshToken = await _readWriteContext.RefreshTokens
                        .FirstOrDefaultAsync(rt => rt.UserId == user.Id, cancellationToken);

                    if (existingRefreshToken == null)
                    {
                        _readWriteContext.RefreshTokens.Add(new RefreshToken
                        {
                            Id = SequentialGuid.Create(),
                            Token = refreshToken,
                            ExpiryTime = DateTime.UtcNow.AddDays(30),
                            UserId = user.Id,
                            IsRevoked = false,
                        });
                    }
                    else
                    {
                        existingRefreshToken.Token = refreshToken;
                        existingRefreshToken.ExpiryTime = DateTime.UtcNow.AddDays(30);
                        existingRefreshToken.IsRevoked = false;
                    }

                    await _readWriteContext.SaveChangesAsync(cancellationToken);

                    var expiresInMinutes = _configuration.GetValue<double>("JwtSettings:Expires");
                    var expiresIn = DateTime.UtcNow.AddMinutes(expiresInMinutes);

                    Logger.Info(
                        "Login successful for user: {Email}, UserId: {UserId}, Role: {Role}, LoginId: {LoginId}",
                        request.Email, user.Id, user.Role, user.LoginId);

                    return new Result
                    {
                        Success = true,
                        Status = HttpStatusCode.OK,
                        AccessToken = token,
                        RefreshToken = refreshToken,
                        ExpiresIn = expiresIn,
                        TokenType = "Bearer"
                    };
                }
                catch (Exception ex)
                {
                    Logger.Error(ex,
                        "Login failed with exception. Email: {Email}, Error: {ErrorMessage}",
                        request.Email, ex.Message);

                    return new Result
                    {
                        Success = false,
                        Status = HttpStatusCode.InternalServerError,
                        Message = "An error occurred during login. Please try again later."
                    };
                }
            }
        }
    }
}