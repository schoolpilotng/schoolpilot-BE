using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Api.Filters;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities;
using SchoolPilot.Infrastructure.Commands.Feedback;
using SchoolPilot.Infrastructure.Queries.Feedback;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/feedback")]
    [ApiController]
    public class FeedbackController : BaseApiController
    {
        private readonly IMediator _mediator;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="mediator"></param>
        /// <param name="redisCache"></param>
        public FeedbackController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [ValidateModel]
        public async Task<IActionResult> CreateAsync([FromBody] CreateFeedback.Request command)
        {
            command.AccountId = AccountId.GetValueOrDefault();
            command.UserId = UserId.GetValueOrDefault();
            command.AffiliationId = await GetSingleUserAffiliationId();

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        /// <summary>Submit feedback. Any authenticated user.</summary>
        [HttpGet("")]
        public async Task<IActionResult> GetAllAsync([FromQuery] GetAllFeedback.Query query)
        {
            if (!User.IsInRole("SuperAdmin"))
                return Forbid();
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("mine")]
        public async Task<IActionResult> GetMineAsync([FromQuery] GetMyFeedback.Query query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            query.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPut("{id:guid}")]
        [ValidateModel]
        //[UserPermissionFilter(ResourceType.Categorized, ParentPermission.Users, PermissionActions.Edit)]
        public async Task<IActionResult> UpdateAsync([FromRoute] Guid id, [FromBody] UpdateFeedback.Request command)
        {
            if (!User.IsInRole("SuperAdmin"))
                return Forbid();

            command.FeedbackId = id;
            command.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(command);
            return Respond(result);
        }
    }
}
