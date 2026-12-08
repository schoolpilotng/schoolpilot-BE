

using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SchoolPilot.Data.Context;
using SchoolPilot.Infrastructure.Interfaces;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class RefreshUserToken
    {
        public class Request : IRequest<RefreshTokenResult>
        {
            public string RefreshToken { get; set; }
        }

        public class RefreshTokenResult
        {
            public bool Success { get; set; }
            public string AccessToken { get; set; }
            public string RefreshToken { get; set; }
            public DateTime ExpiresIn { get; set; }
        }

        public class Handler : IRequestHandler<Request, RefreshTokenResult>
        {
            private readonly ReadWriteSchoolPilotContext _context;
            private readonly ITokenService _tokenService;
            private readonly IConfiguration _configuration;

            public Handler(
                ReadWriteSchoolPilotContext context,
                ITokenService tokenService,
                IConfiguration configuration)
            {
                _context = context;
                _tokenService = tokenService;
                _configuration = configuration;
            }

            public async Task<RefreshTokenResult> Handle(Request request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.RefreshToken))
                {
                    return new RefreshTokenResult { Success = false };
                }

                var storedToken = await _context.RefreshTokens
                    .Include(rt => rt.User)
                    .FirstOrDefaultAsync(rt =>
                        rt.Token == request.RefreshToken &&
                        !rt.IsRevoked &&
                        rt.ExpiryTime > DateTime.UtcNow,
                        cancellationToken);

                if (storedToken == null || storedToken.User == null)
                {
                    return new RefreshTokenResult { Success = false };
                }

                var newRefreshToken = _tokenService.GenerateRefreshToken();

                storedToken.Token = newRefreshToken;

                var newAccessToken = await _tokenService.GenerateToken(storedToken.User);

                await _context.SaveChangesAsync(cancellationToken);

                var expiresMinutes = _configuration.GetValue<double>("JwtSettings:Expires");

                return new RefreshTokenResult
                {
                    Success = true,
                    AccessToken = newAccessToken,
                    RefreshToken = newRefreshToken,
                    ExpiresIn = DateTime.UtcNow.AddMinutes(expiresMinutes)
                };
            }
        }
    }
}
