using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Chat;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Chat
{
    public static class GetMyChatRooms
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid CallerUserId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<RoomModel> Items { get; set; } = new();
            public Result() : base(HttpStatusCode.OK) { }
            public Result(string error) : base(error) { }
        }

        public class RoomModel
        {
            public Guid ChatRoomId { get; set; }
            public string DisplayName { get; set; } = "";
            public Guid? OtherUserId { get; set; }
            public string? OtherUserName { get; set; }
            public string? OtherUserPhotoUrl { get; set; }
            public string? LastMessagePreview { get; set; }
            public DateTime? LastMessageOn { get; set; }
            public Guid? LastMessageSenderId { get; set; }
            public int UnreadCount { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;

            public Handler(ReadSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var memberships = await _context.ChatMembers
                    .Where(m => m.AccountId == request.AccountId
                        && m.UserId == request.CallerUserId
                        && m.LeftOn == null
                        && !m.IsDeprecated)
                    .Select(m => new { m.ChatRoomId, m.LastReadOn })
                    .ToListAsync(ct);

                if (!memberships.Any())
                    return new Result();

                var roomIds = memberships.Select(m => m.ChatRoomId).ToList();

                var rooms = await _context.ChatRooms
                    .Where(r => roomIds.Contains(r.Id) && !r.IsDeprecated)
                    .OrderByDescending(r => r.LastMessageOn)
                    .ToListAsync(ct);

                var otherMembers = await _context.ChatMembers
                    .Where(m => roomIds.Contains(m.ChatRoomId)
                        && m.UserId != request.CallerUserId
                        && m.LeftOn == null
                        && !m.IsDeprecated)
                    .Select(m => new { m.ChatRoomId, m.UserId })
                    .ToListAsync(ct);

                var otherUserIds = otherMembers.Select(m => m.UserId).Distinct().ToList();

                var users = await _context.Users
                    .Where(u => otherUserIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.FirstName, u.LastName })
                    .ToDictionaryAsync(u => u.Id, ct);

                var latestMessages = await _context.ChatMessages
                    .Where(m => roomIds.Contains(m.ChatRoomId) && !m.IsDeleted && !m.IsDeprecated)
                    .GroupBy(m => m.ChatRoomId)
                    .Select(g => new
                    {
                        ChatRoomId = g.Key,
                        Body = g.OrderByDescending(x => x.CreatedOn).Select(x => x.Body).FirstOrDefault(),
                        SenderUserId = g.OrderByDescending(x => x.CreatedOn).Select(x => x.SenderUserId).FirstOrDefault(),
                    })
                    .ToListAsync(ct);

                var latestByRoom = latestMessages.ToDictionary(x => x.ChatRoomId);

                var unreadByRoom = new Dictionary<Guid, int>();
                foreach (var m in memberships)
                {
                    var baseline = m.LastReadOn ?? DateTime.MinValue;
                    var count = await _context.ChatMessages
                        .Where(x => x.ChatRoomId == m.ChatRoomId
                            && !x.IsDeleted
                            && !x.IsDeprecated
                            && x.SenderUserId != request.CallerUserId
                            && (x.CreatedOn ?? DateTime.MinValue) > baseline)
                        .CountAsync(ct);
                    unreadByRoom[m.ChatRoomId] = count;
                }

                var items = new List<RoomModel>();
                foreach (var room in rooms)
                {
                    var other = otherMembers.FirstOrDefault(m => m.ChatRoomId == room.Id);
                    var otherUser = other != null && users.TryGetValue(other.UserId, out var u) ? u : null;

                    latestByRoom.TryGetValue(room.Id, out var latest);

                    items.Add(new RoomModel
                    {
                        ChatRoomId = room.Id,
                        DisplayName = otherUser != null
                            ? $"{otherUser.FirstName} {otherUser.LastName}".Trim()
                            : (room.Name ?? "Chat"),
                        OtherUserId = other?.UserId,
                        OtherUserName = otherUser != null
                            ? $"{otherUser.FirstName} {otherUser.LastName}".Trim()
                            : null,
                        LastMessagePreview = latest?.Body,
                        LastMessageOn = room.LastMessageOn,
                        LastMessageSenderId = latest?.SenderUserId,
                        UnreadCount = unreadByRoom.TryGetValue(room.Id, out var c) ? c : 0,
                    });
                }

                return new Result { Items = items };
            }
        }
    }
}