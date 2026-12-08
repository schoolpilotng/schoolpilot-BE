

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Users
{
    public static class LogoutUser
    {
        public class Request : IRequest<Result>
        {
            public Guid UserId { get; set; }
        }

        public class Result : IActionResult
        {
            public bool Success { get; set; }
            public HttpStatusCode Status { get; set; }
            public string Message { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var refreshToken = await _context.RefreshTokens
                    .FirstOrDefaultAsync(rt => rt.UserId == request.UserId && !rt.IsRevoked, cancellationToken);

                if (refreshToken != null)
                {
                    refreshToken.IsRevoked = true;
                    await _context.SaveChangesAsync(cancellationToken);
                }

                return new Result
                {
                    Success = true,
                    Status = HttpStatusCode.OK,
                    Message = "Logged out successfully"
                };
            }
        }
    }
}
