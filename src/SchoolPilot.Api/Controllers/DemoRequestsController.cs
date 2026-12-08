using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.DemoRequests;
using SchoolPilot.Infrastructure.Queries.DemoRequests;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/demo-requests")]
    [ApiController]
    public class DemoRequestsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DemoRequestsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Public — accepts demo requests from the marketing page.
        /// No auth. Rate-limit per IP at the gateway.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> CreateDemoRequest([FromBody] CreateDemoRequest.Request request)
        {
            request.RequestedFromIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await _mediator.Send(request);
            return StatusCode((int)result.Status, new { message = result.Message, id = result.DemoRequestId });
        }

        /// <summary>
        /// Super admin only — reads the queue.
        /// </summary>
        [HttpGet]
        [Authorize(Roles = nameof(UserRole.SuperAdmin))]
        public async Task<IActionResult> GetDemoRequests([FromQuery] GetDemoRequests.Query query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>
        /// Super admin only — mark a request as Contacted / DemoBooked / etc.
        /// </summary>
        [HttpPatch("{id:guid}/status")]
        [Authorize(Roles = nameof(UserRole.SuperAdmin))]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateDemoRequestStatus.Request request)
        {
            request.DemoRequestId = id;
            request.UserId = Guid.TryParse(User.FindFirst("sub")?.Value, out var uid) ? uid : Guid.Empty;

            var result = await _mediator.Send(request);
            return StatusCode((int)result.Status, new { message = result.Message });
        }
    }
}