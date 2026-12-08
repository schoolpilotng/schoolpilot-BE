
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Chat;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Hubs;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Chat
{
    public static class StartDirectChat
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid CallerUserId { get; set; }
            public Guid TargetUserId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Guid ChatRoomId { get; set; }
            public string? Message { get; set; }

            public Result(string error) : base(error) { Message = error; }
            public Result(Guid roomId, string message) : base(HttpStatusCode.OK)
            {
                ChatRoomId = roomId;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;
            private readonly IHubContext<ChatHub> _hub;

            public Handler(ReadWriteSchoolPilotContext context, IHubContext<ChatHub> hub)
            {
                _context = context;
                _hub = hub;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                if (request.CallerUserId == request.TargetUserId)
                    return new Result("You cannot start a chat with yourself.");

                var caller = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == request.CallerUserId && !u.IsDeprecated, ct);
                var target = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == request.TargetUserId && !u.IsDeprecated, ct);

                if (caller == null || target == null)
                    return new Result("User not found.");

                var callerInAccount = await _context.UserAffiliations
                    .AnyAsync(a => a.UserId == caller.Id
                        && a.AccountId == request.AccountId
                        && !a.IsDeprecated, ct);
                var targetInAccount = await _context.UserAffiliations
                    .AnyAsync(a => a.UserId == target.Id
                        && a.AccountId == request.AccountId
                        && !a.IsDeprecated, ct);

                if (!callerInAccount || !targetInAccount)
                    return new Result("Both users must belong to the same account.");

                var key = ComputeKey(caller.Id, target.Id);

                var existing = await _context.ChatRooms
                    .FirstOrDefaultAsync(r => r.AccountId == request.AccountId
                        && r.DirectRoomKey == key
                        && !r.IsDeprecated, ct);

                if (existing != null)
                {
                    await NotifyRoomCreatedAsync(_hub, caller, target, existing.Id, ct);
                    return new Result(existing.Id, "Existing chat room.");
                }

                var room = new ChatRoom
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    Name = null,
                    Type = ChatRoomType.Direct,
                    DirectRoomKey = key,
                    CreatedOn = DateTime.UtcNow,
                    IsDeprecated = false,
                };
                _context.ChatRooms.Add(room);

                _context.ChatMembers.Add(new ChatMember
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    ChatRoomId = room.Id,
                    UserId = caller.Id,
                    JoinedOn = DateTime.UtcNow,
                    IsDeprecated = false,
                });
                _context.ChatMembers.Add(new ChatMember
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    ChatRoomId = room.Id,
                    UserId = target.Id,
                    JoinedOn = DateTime.UtcNow,
                    IsDeprecated = false,
                });

                await _context.SaveChangesAsync(ct);

                Logger.Info("Direct chat created: {RoomId} between {A} and {B}",
                    room.Id, caller.Id, target.Id);

                await NotifyRoomCreatedAsync(_hub, caller, target, room.Id, ct);

                return new Result(room.Id, "Chat room created.");
            }

            private static string ComputeKey(Guid a, Guid b)
            {
                return a.CompareTo(b) < 0 ? $"{a}:{b}" : $"{b}:{a}";
            }

            private static async Task NotifyRoomCreatedAsync(
                IHubContext<ChatHub> hub,
                User caller,
                User target,
                Guid roomId,
                CancellationToken ct)
            {
                var callerName = $"{caller.FirstName} {caller.LastName}".Trim();
                var targetName = $"{target.FirstName} {target.LastName}".Trim();

                await hub.Clients
                    .Group(ChatHub.UserGroup(target.Id))
                    .SendAsync("ChatRoomCreated", new
                    {
                        roomId,
                        otherUserId = caller.Id,
                        otherUserName = callerName,
                        createdOn = DateTime.UtcNow,
                    }, ct);

                await hub.Clients
                    .Group(ChatHub.UserGroup(caller.Id))
                    .SendAsync("ChatRoomCreated", new
                    {
                        roomId,
                        otherUserId = target.Id,
                        otherUserName = targetName,
                        createdOn = DateTime.UtcNow,
                    }, ct);
            }
        }
    }
}