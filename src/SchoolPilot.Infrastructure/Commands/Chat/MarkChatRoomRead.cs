using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Data.Context;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.Chat
{
    public static class MarkChatRoomRead
    {
        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid CallerUserId { get; set; }
            public Guid ChatRoomId { get; set; }
        }

        public class Result : BasicActionResult
        {
            public Result() : base(HttpStatusCode.OK) { }
            public Result(string error) : base(error) { }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;

            public Handler(ReadWriteSchoolPilotContext context) => _context = context;

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                var member = await _context.ChatMembers
                    .FirstOrDefaultAsync(m => m.ChatRoomId == request.ChatRoomId
                        && m.UserId == request.CallerUserId
                        && m.AccountId == request.AccountId
                        && !m.IsDeprecated, ct);

                if (member == null)
                    return new Result("Room not found.");

                member.LastReadOn = DateTime.UtcNow;
                await _context.SaveChangesAsync(ct);

                return new Result();
            }
        }
    }
}