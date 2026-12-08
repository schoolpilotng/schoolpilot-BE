using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Infrastructure.Commands.Chat;
using SchoolPilot.Infrastructure.Queries.Chat;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)Common.Enums.ApiVersions.v1)]
    [Route("api/{version}/chat")]
    [ApiController]
    public class ChatController : BaseApiController
    {
        private readonly IMediator _mediator;

        public ChatController(IMediator mediator)
            : base(mediator, null!)
        {
            _mediator = mediator;
        }

        /// <summary>Start (or reuse) a direct chat with a target user.</summary>
        [HttpPost("direct/{targetUserId:guid}")]
        public async Task<IActionResult> StartDirectAsync([FromRoute] Guid targetUserId)
        {
            var result = await _mediator.Send(new StartDirectChat.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
                CallerUserId = UserId.GetValueOrDefault(),
                TargetUserId = targetUserId,
            });
            return Respond(result);
        }

        /// <summary>Send a message to a chat room.</summary>
        [HttpPost("rooms/{roomId:guid}/messages")]
        public async Task<IActionResult> SendMessageAsync(
            [FromRoute] Guid roomId,
            [FromBody] SendChatMessage.Request command)
        {
            command.AccountId = AccountId.GetValueOrDefault();
            command.CallerUserId = UserId.GetValueOrDefault();
            command.ChatRoomId = roomId;
            var result = await _mediator.Send(command);
            return Respond(result);
        }

        /// <summary>Mark all messages in a room as read by the caller.</summary>
        [HttpPost("rooms/{roomId:guid}/read")]
        public async Task<IActionResult> MarkReadAsync([FromRoute] Guid roomId)
        {
            var result = await _mediator.Send(new MarkChatRoomRead.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
                CallerUserId = UserId.GetValueOrDefault(),
                ChatRoomId = roomId,
            });
            return Respond(result);
        }

        /// <summary>List the caller's chat rooms with unread counts.</summary>
        [HttpGet("rooms")]
        public async Task<IActionResult> GetRoomsAsync()
        {
            var result = await _mediator.Send(new GetMyChatRooms.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                CallerUserId = UserId.GetValueOrDefault(),
            });
            return Ok(result);
        }

        /// <summary>Messages in a room, paginated. Use `since` for polling.</summary>
        [HttpGet("rooms/{roomId:guid}/messages")]
        public async Task<IActionResult> GetMessagesAsync(
            [FromRoute] Guid roomId,
            [FromQuery] int page = 1,
            [FromQuery] int pageLength = 50,
            [FromQuery] DateTime? since = null)
        {
            var result = await _mediator.Send(new GetChatMessages.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                CallerUserId = UserId.GetValueOrDefault(),
                ChatRoomId = roomId,
                Page = page,
                PageLength = pageLength,
                Since = since,
            });
            return Ok(result);
        }

        /// <summary>Users the caller can start a chat with.</summary>
        [HttpGet("recipients")]
        public async Task<IActionResult> GetRecipientsAsync([FromQuery] string? search)
        {
            var result = await _mediator.Send(new GetChatRecipients.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                CallerUserId = UserId.GetValueOrDefault(),
                Search = search,
            });
            return Ok(result);
        }
    }
}