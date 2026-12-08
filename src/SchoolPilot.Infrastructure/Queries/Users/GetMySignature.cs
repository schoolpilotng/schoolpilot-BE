

using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Users
{
    public static class GetMySignature
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }
        }

        public class Result
        {
            public Guid? SignatureFileId { get; set; }
            public string SignatureUrl { get; set; }
            public string Message { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context)
            {
                _context = context;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var user = await _context.Users
                    .Where(u => u.Id == request.UserId)
                    .Select(u => new
                    {
                        u.SignatureFileId,
                        SignatureUrl = u.SignatureFile != null
                            ? u.SignatureFile.PublicUrl
                            : null
                    })
                    .FirstOrDefaultAsync(ct);

                if (user == null)
                    return new Result { Message = "User not found" };

                return new Result
                {
                    SignatureFileId = user.SignatureFileId,
                    SignatureUrl = user.SignatureUrl
                };
            }
        }
    }
}
