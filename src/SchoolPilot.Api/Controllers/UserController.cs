

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Api.Filters;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Infrastructure.Commands.Assets;
using SchoolPilot.Infrastructure.Commands.Users;
using SchoolPilot.Infrastructure.Queries.Students;
using SchoolPilot.Infrastructure.Queries.Users;
using StackExchange.Redis.Extensions.Core.Abstractions;
using System.Net;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/users")]
    [ApiController]
    public class UserController : BaseApiController
    {
        private readonly IMediator _mediator;

        public UserController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Route("")]
        public async Task<IActionResult> GetUsersAsync([FromQuery] GetUsers.Query query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            query.UserId = UserId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("{id}")]
        public async Task<IActionResult> GetUserByIdAsync([FromRoute] Guid id)
        {
            var query = new GetUserById.Query()
            {
                Id = id,
                AccountId = AccountId.GetValueOrDefault(),
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("{userId}/permissions")]
        [UserPermissionFilter(ResourceType.Categorized, ParentPermission.Users, PermissionActions.Add, PermissionActions.Edit)]
        public async Task<IActionResult> GetUserPermissionsAsync(Guid userId)
        {
            var request = new GetUserRegularPermissions.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = userId,
            };

            var result = await Mediator.Send(request);
            return result == null ?
                NotFound() :
                Ok(result);
        }

        [HttpPut]
        [Route("{userId}/permissions")]
        [UserPermissionFilter(ResourceType.Categorized, ParentPermission.Users, PermissionActions.Add, PermissionActions.Edit)]
        public async Task<IActionResult> EditUserPermissionsAsync([FromRoute] Guid userId, [FromBody] UpdatePermissions.Command request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.RequestUserId = UserId.GetValueOrDefault();
            request.UserId = userId;
            var result = await Mediator.Send(request);
            return Ok(result.StatusCode);
        }

        [HttpGet]
        [Route("current")]
        public IActionResult GetCurrent()
        {
            return Ok(new
            {
                Id = UserId,
                CurrentUser.FirstName,
                CurrentUser.LastName,
                CurrentUser.Email,
                IsSupportUser,
                AllowEmergencyAccessRequest
            });
        }

        [HttpPost]
        [Route("create-invite")]
        [ValidateModel]
        [UserPermissionFilter(ResourceType.Categorized, ParentPermission.Users, PermissionActions.Add)]
        public async Task<IActionResult> CreateInviteAsync([FromBody] CreateUser.Request command)
        {
            command.AccountId = AccountId.GetValueOrDefault();
            command.UserId = UserId.GetValueOrDefault();
            command.AffiliationId = await GetSingleUserAffiliationId();
            var result = await _mediator.Send(command);
            return Respond(result);
        }

        [HttpPut]
        [Route("me")]
        [ValidateModel]
        public async Task<IActionResult> UpdateMyProfileAsync([FromBody] UpdateUser.Request command)
        {
            command.TargetUserId = await GetSingleUserAffiliationId();      
            command.AccountId = AccountId.GetValueOrDefault();
            command.CallerAffiliationId = await GetSingleUserAffiliationId();

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        [HttpPut]
        [Route("{id:guid}")]
        [ValidateModel]
        [UserPermissionFilter(ResourceType.Categorized, ParentPermission.Users, PermissionActions.Edit)]
        public async Task<IActionResult> UpdateUserAsync(Guid id, [FromBody] UpdateUser.Request command)
        {
            command.TargetUserId = id;                                        
            command.AccountId = AccountId.GetValueOrDefault();
            command.CallerAffiliationId = await GetSingleUserAffiliationId();

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> LogoutAsync()
        {

            var userId = UserId.GetValueOrDefault();

            await _mediator.Send(new LogoutUser.Request { UserId = userId });

            Response.Cookies.Delete("refreshToken", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,            
                SameSite = SameSiteMode.None,
                Path = "/"
            });

            return Ok(new { Message = "Logged out successfully" });
        }

        [HttpGet("signature/me")]
        public async Task<IActionResult> GetMySignatureAsync()
        {
            var query = new GetMySignature.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault()
            };

            var result = await _mediator.Send(query);

            if (string.IsNullOrEmpty(result.Message))
                return Ok(result);

            return BadRequest(result);
        }

        [HttpPost("signature")]
        public async Task<IActionResult> SaveUserSignatureAsync(
            [FromBody] SaveUserSignature.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(request);

            if (string.IsNullOrEmpty(result.Message))
                return Ok(result);

            return BadRequest(result);
        }
    }
}
