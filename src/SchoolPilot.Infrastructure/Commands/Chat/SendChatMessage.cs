using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Chat;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Hubs;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Chat
{
    public static class SendChatMessage
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid CallerUserId { get; set; }
            public Guid ChatRoomId { get; set; }
            public string Body { get; set; } = "";
            public Guid? ReplyToMessageId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Guid MessageId { get; set; }
            public DateTime SentOn { get; set; }
            public string? Message { get; set; }

            public Result(string error) : base(error) { Message = error; }
            public Result(Guid messageId, DateTime sentOn) : base(HttpStatusCode.Created)
            {
                MessageId = messageId;
                SentOn = sentOn;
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
                var body = (request.Body ?? "").Trim();

                if (string.IsNullOrWhiteSpace(body))
                    return new Result("Message cannot be empty.");

                if (body.Length > 4000)
                    return new Result("Message is too long.");

                var isMember = await _context.ChatMembers
                    .AnyAsync(m => m.ChatRoomId == request.ChatRoomId
                        && m.UserId == request.CallerUserId
                        && m.LeftOn == null
                        && !m.IsDeprecated
                        && m.AccountId == request.AccountId, ct);

                if (!isMember)
                    return new Result("You are not a member of this chat room.");

                var sender = await _context.Users
                    .Where(u => u.Id == request.CallerUserId)
                    .Select(u => new { u.FirstName, u.LastName })
                    .FirstOrDefaultAsync(ct);

                var senderName = sender != null
                    ? $"{sender.FirstName} {sender.LastName}".Trim()
                    : "Unknown";

                var now = DateTime.UtcNow;

                var message = new ChatMessage
                {
                    Id = SequentialGuid.Create(),
                    AccountId = request.AccountId,
                    ChatRoomId = request.ChatRoomId,
                    SenderUserId = request.CallerUserId,
                    Body = body,
                    Type = ChatMessageType.Text,
                    ReplyToMessageId = request.ReplyToMessageId,
                    CreatedOn = now,
                    IsDeprecated = false,
                };
                _context.ChatMessages.Add(message);

                var room = await _context.ChatRooms
                    .FirstOrDefaultAsync(r => r.Id == request.ChatRoomId, ct);
                if (room != null)
                {
                    room.LastMessageOn = now;
                    room.ModifiedOn = now;
                }

                await _context.SaveChangesAsync(ct);

                Logger.Info("Chat message {MessageId} sent to room {RoomId} by {UserId}",
                    message.Id, room?.Id, request.CallerUserId);

                await _hub.Clients
                    .Group($"chat:{request.ChatRoomId}")
                    .SendAsync("NewMessage", new
                    {
                        roomId = request.ChatRoomId,
                        id = message.Id,
                        senderUserId = request.CallerUserId,
                        senderName,
                        body = message.Body,
                        createdOn = message.CreatedOn,
                        isDeleted = false,
                    });

                return new Result(message.Id, now);
            }
        }
    }
}