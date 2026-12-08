

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Api.Filters;
using SchoolPilot.Data.Entities.Users;
using StackExchange.Redis.Extensions.Core.Abstractions;
using SchoolPilot.Infrastructure.Commands.School;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/staff")]
    [ApiController]
    public class StaffController : BaseApiController
    {
        private readonly IMediator _mediator;

        public StaffController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [Route("")]
        [ValidateModel]
        [UserPermissionFilter(ResourceType.Categorized, ParentPermission.Users, PermissionActions.Add, PermissionActions.Edit)]
        public async Task<IActionResult> CreateSchoolAccountAsync([FromBody] CreateSchoolAccount.Request query)
        {
            var result = await _mediator.Send(query);
            if (string.IsNullOrEmpty(result.ErrorMessage))
            {
                return Ok(result);
            }

            return BadRequest(result.ErrorMessage);
        }
    }
}
