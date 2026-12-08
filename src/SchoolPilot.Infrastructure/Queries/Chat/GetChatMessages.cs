using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Chat
{
    public static class GetChatMessages
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            public Guid AccountId { get; set; }
            public Guid CallerUserId { get; set; }
            public Guid ChatRoomId { get; set; }

            public int Page { get; set; } = 1;
            public int PageLength { get; set; } = 50;

            public DateTime? Since { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<MessageModel> Items { get; set; } = new();
            public int ItemCount { get; set; }

            public Result() : base(HttpStatusCode.OK) { }
            public Result(string error) : base(error) { }
        }

        public class MessageModel
        {
            public Guid Id { get; set; }
            public Guid SenderUserId { get; set; }
            public string SenderName { get; set; } = "";
            public string Body { get; set; } = "";
            public Guid? ReplyToMessageId { get; set; }
            public bool IsDeleted { get; set; }
            public DateTime? CreatedOn { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var isMember = await _context.ChatMembers
                    .AnyAsync(m => m.ChatRoomId == request.ChatRoomId
                        && m.UserId == request.CallerUserId
                        && m.AccountId == request.AccountId
                        && !m.IsDeprecated
                        && m.LeftOn == null, ct);

                if (!isMember)
                    return new Result("You are not a member of this room.");

                var query = _context.ChatMessages
                    .Where(m => m.ChatRoomId == request.ChatRoomId
                        && m.AccountId == request.AccountId
                        && !m.IsDeprecated);

                if (request.Since.HasValue)
                {
                    query = query.Where(m => (m.CreatedOn ?? DateTime.MinValue) > request.Since.Value);
                }

                var total = await query.CountAsync(ct);

                var page = Math.Max(1, request.Page);
                var pageLength = Math.Clamp(request.PageLength, 1, 200);

                var messages = await query
                    .OrderByDescending(m => m.CreatedOn)
                    .Skip((page - 1) * pageLength)
                    .Take(pageLength)
                    .ToListAsync(ct);

                var senderIds = messages.Select(m => m.SenderUserId).Distinct().ToList();
                var senders = await _context.Users
                    .Where(u => senderIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.FirstName, u.LastName })
                    .ToDictionaryAsync(u => u.Id, ct);

                var items = messages.Select(m =>
                {
                    senders.TryGetValue(m.SenderUserId, out var s);
                    return new MessageModel
                    {
                        Id = m.Id,
                        SenderUserId = m.SenderUserId,
                        SenderName = s != null ? $"{s.FirstName} {s.LastName}".Trim() : "Unknown",
                        Body = m.IsDeleted ? "" : m.Body,
                        ReplyToMessageId = m.ReplyToMessageId,
                        IsDeleted = m.IsDeleted,
                        CreatedOn = m.CreatedOn,
                    };
                }).ToList();

                return new Result { Items = items, ItemCount = total };
            }
        }
    }
}