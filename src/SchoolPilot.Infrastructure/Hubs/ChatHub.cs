using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NLog;
using SchoolPilot.Data.Context;
using System.Security.Claims;

namespace SchoolPilot.Infrastructure.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ReadWriteSchoolPilotContext _context;

        public ChatHub(ReadWriteSchoolPilotContext context)
        {
            _context = context;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = GetUserId();
            if (userId != null)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId.Value));
            }
            await base.OnConnectedAsync();
        }

        public async Task JoinRooms(IEnumerable<string> roomIds)
        {
            var accountId = GetAccountId();
            var userId = GetUserId();
            if (accountId == null || userId == null) return;

            foreach (var roomIdStr in roomIds ?? Enumerable.Empty<string>())
            {
                if (!Guid.TryParse(roomIdStr, out var roomId)) continue;

                var isMember = _context.ChatMembers.Any(m =>
                    m.ChatRoomId == roomId
                    && m.UserId == userId.Value
                    && m.AccountId == accountId.Value
                    && m.LeftOn == null
                    && !m.IsDeprecated);

                if (!isMember) continue;

                await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(roomId));
            }
        }

        public async Task JoinRoom(string roomId)
        {
            var accountId = GetAccountId();
            var userId = GetUserId();
            if (accountId == null || userId == null) return;
            if (!Guid.TryParse(roomId, out var roomGuid)) return;

            var isMember = _context.ChatMembers.Any(m =>
                m.ChatRoomId == roomGuid
                && m.UserId == userId.Value
                && m.AccountId == accountId.Value
                && m.LeftOn == null
                && !m.IsDeprecated);

            if (!isMember) return;

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(roomGuid));
        }

        public async Task Typing(string roomId)
        {
            if (!Guid.TryParse(roomId, out var roomGuid)) return;
            var userId = GetUserId();
            var userName = GetUserName();
            if (userId == null) return;

            await Clients.OthersInGroup(GroupName(roomGuid))
                .SendAsync("UserTyping", new
                {
                    roomId = roomGuid,
                    userId = userId.Value,
                    userName,
                });
        }

        public async Task StopTyping(string roomId)
        {
            if (!Guid.TryParse(roomId, out var roomGuid)) return;
            var userId = GetUserId();
            if (userId == null) return;

            await Clients.OthersInGroup(GroupName(roomGuid))
                .SendAsync("UserStoppedTyping", new
                {
                    roomId = roomGuid,
                    userId = userId.Value,
                });
        }

        private Guid? GetUserId()
        {
            var raw = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(raw, out var id) ? id : null;
        }

        private Guid? GetAccountId()
        {
            var raw = Context.User?.FindFirst("account_id")?.Value
                ?? Context.User?.FindFirst("accountId")?.Value;
            return Guid.TryParse(raw, out var id) ? id : null;
        }

        private string GetUserName()
        {
            var first = Context.User?.FindFirst(ClaimTypes.GivenName)?.Value;
            var last = Context.User?.FindFirst(ClaimTypes.Surname)?.Value;
            var name = $"{first} {last}".Trim();
            return string.IsNullOrWhiteSpace(name) ? "Someone" : name;
        }

        public static string GroupName(Guid roomId) => $"chat:{roomId}";
        public static string UserGroup(Guid userId) => $"user:{userId}";
    }
}