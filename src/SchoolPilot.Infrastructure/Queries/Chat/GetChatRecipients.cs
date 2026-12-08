using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Chat
{
    public static class GetChatRecipients
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid CallerUserId { get; set; }
            public string? Search { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<RecipientModel> Items { get; set; } = new();
            public Result() : base(HttpStatusCode.OK) { }
            public Result(string error) : base(error) { }
        }

        public class RecipientModel
        {
            public Guid UserId { get; set; }
            public string Name { get; set; } = "";
            public string Email { get; set; } = "";
            public string? Role { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var userIdsInAccount = await _context.UserAffiliations
                    .Where(a => a.AccountId == request.AccountId
                        && !a.IsDeprecated
                        && a.Status == UserStatus.Active)
                    .Select(a => a.UserId)
                    .Distinct()
                    .ToListAsync(ct);

                var query = _context.Users
                    .Where(u => userIdsInAccount.Contains(u.Id)
                        && u.Id != request.CallerUserId
                        && !u.IsDeprecated);

                if (!string.IsNullOrWhiteSpace(request.Search))
                {
                    var term = request.Search.Trim().ToLower();
                    query = query.Where(u =>
                        u.FirstName.ToLower().Contains(term) ||
                        u.LastName.ToLower().Contains(term) ||
                        u.Email.ToLower().Contains(term));
                }

                var users = await query
                    .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                    .Take(50)
                    .Select(u => new RecipientModel
                    {
                        UserId = u.Id,
                        Name = (u.FirstName + " " + u.LastName).Trim(),
                        Email = u.Email,
                        Role = u.Role.ToString(),
                    })
                    .ToListAsync(ct);

                return new Result { Items = users };
            }
        }
    }
}