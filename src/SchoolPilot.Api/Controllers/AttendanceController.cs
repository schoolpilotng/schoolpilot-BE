

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.Attendance;
using SchoolPilot.Infrastructure.Queries.Attendance;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/attendance")]
    [ApiController]
    public class AttendanceController : BaseApiController
    {
        private readonly IMediator _mediator;

        public AttendanceController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Route("list")]
        public async Task<IActionResult> GetAttendanceSessionsAsync([FromQuery] GetAttendanceSessions.Query query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("session/{sessionId}/details")]
        public async Task<IActionResult> GetAttendanceSessionDetailsAsync([FromRoute] Guid sessionId)
        {
            var query = new GetAttendanceSessionDetails.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                SessionId = sessionId
            };
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("class/{classRoomId:guid}/weekly")]
        public async Task<IActionResult> GetClassWeeklyAttendanceAsync([FromRoute] Guid classRoomId, [FromQuery] DateOnly from, [FromQuery] DateOnly to)
        {
            var query = new GetClassWeeklyAttendance.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                ClassRoomId = classRoomId,
                StartDate = from,
                EndDate = to,
            };
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost]
        [Route("bulk-mark-attendance")]
        public async Task<IActionResult> BulkMarkAttendanceAsync([FromBody] BulkMarkAttendance.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();
            var result = await _mediator.Send(request);
            return Respond(result);
        }

        [HttpGet]
        [Route("dashboard-stats")]
        public async Task<IActionResult> GetAttendanceDashboardStatsAsync([FromQuery] GetAttendanceDashboardStats.Query query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
