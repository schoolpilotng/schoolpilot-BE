

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Api.Attributes;
using SchoolPilot.Api.Filters;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Infrastructure.Commands.School;
using SchoolPilot.Infrastructure.Queries.Accounts;
using SchoolPilot.Infrastructure.Queries.Dashboard;
using SchoolPilot.Infrastructure.Queries.School;
using SchoolPilot.Infrastructure.Queries.Schools;
using StackExchange.Redis.Extensions.Core.Abstractions;
using System.Net;
using FileResult = SchoolPilot.Api.HttpActionResults.FileResult;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/accounts")]
    [ApiController]
    public class AccountController : BaseApiController
    {
        private readonly IMediator _mediator;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="mediator"></param>
        /// <param name="redisCache"></param>
        public AccountController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache) 
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Get accounts currently bound to the current user. this endpoint does not require account scoping
        /// </summary>
        /// <param name="page"></param>
        /// <param name="pageLength"></param>
        /// <returns></returns>

        [HttpGet]
        [Route("")]
        public async Task<IActionResult> GetAccountsAsync([FromQuery] int page, int pageLength, int role)
        {
            //EnsureAuthState();

            if (HttpMethods.IsOptions(Request.Method))
            {
                return Ok();
            }

            var query = new GetAccounts.Query
            {
                UserId = UserId,
                Page = page,
                PageLength = pageLength,
                Role = role
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("slim")]
        public async Task<IActionResult> GetSchoolDetailsAsync()
        {
            var query = new GetSchoolDetails.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("all-default")]
        public async Task<IActionResult> GetSchoolsAsync([FromQuery] Guid accountId)
        {
            var result = await _mediator.Send(new GetAllDefaultSchools.Query
            {
                AccountId = accountId,
                UserId = UserId.GetValueOrDefault()
            });


            return Ok(result);
        }

        [HttpGet]
        [Route("activity-logs")]
        public async Task<IActionResult> GetActivityLogsAsync([FromQuery] GetActivityLogs.Query query)
        {
            if (query == null)
            {
                query = new GetActivityLogs.Query
                {
                    Page = 1,
                    PageLength = 100
                };
            }
            query.AccountId = AccountId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("activity-log/{id}/details")]
        [ValidateModel]
        //[UserPermissionFilter(ResourceType.Categorized, ParentPermission.ActivityLog, PermissionActions.View)]
        public async Task<IActionResult> GetActivityLogDetailsAsync(Guid id)
        {
            var query = new GetActivityLogDetails.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                ActivityLogId = id,
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("dashboard-count")]
        public async Task<IActionResult> GetDashBoardCountAsync()
        {
            var query = new GetDashboardCounts.Request
            {
                AccountId = AccountId.GetValueOrDefault()
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("assessment-type")]
        public async Task<IActionResult> GetAssessmentTypeConfigsAsync()
        {
            var query = new GetAssessmentTypeConfigs.Request
            {
                AccountId = AccountId.GetValueOrDefault()
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost]
        [Route("assessment-type")]
        public async Task<IActionResult> AssignFormTeacherAsync([FromBody] CreateOrUpdateAssessmentTypeConfig.Request query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            query.UserId = UserId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            if (string.IsNullOrEmpty(result.Message))
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpGet]
        [Route("school-info")]
        public async Task<IActionResult> GetSchoolInformationAsync()
        {
            var request = new GetSchoolInformation.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
            };

            var result = await _mediator.Send(request);
            return Ok(result);
        }

        [HttpPut("{schoolId}/update")]
        public async Task<IActionResult> UpdateSchoolInformationAsync([FromRoute] Guid schoolId, [FromBody] UpdateSchoolInformation.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();
            request.SchoolId = schoolId;

            var result = await _mediator.Send(request);

            if (result.Status == HttpStatusCode.OK)
            {
                return Ok(new { message = result.Message, schoolId = result.SchoolId });
            }

            return StatusCode((int)result.Status, new { message = result.Message });
        }

        [HttpGet]
        [Route("terminal-report/template-preview")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [SwaggerFileResponse(HttpStatusCode.OK, "File Response", null, "application/octet-stream")]
        public async Task<IActionResult> PreviewTerminalReportTemplateAsync()
        {
            var query = new GetTerminalReportTemplatePreview.Query();
            var result = await _mediator.Send(query);
            return new FileResult(result.Content, "application/pdf", "TerminalReportTemplate.pdf", false);
        }

        /// <summary>
        /// Advance from Term 1 → Term 2 or Term 2 → Term 3.
        /// Does NOT promote students.
        /// </summary>
        [HttpPost("{schoolId:guid}/advance-term")]
        //[UserPermissionFilter(ResourceType.Categorized, ParentPermission.School, PermissionActions.Edit)]
        public async Task<IActionResult> AdvanceTermAsync(
            [FromRoute] Guid schoolId,
            [FromBody] AdvanceTerm.Request command)
        {
            command.SchoolId = schoolId;
            command.AccountId = AccountId.GetValueOrDefault();
            command.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        /// <summary>
        /// Read-only preview of what will happen during a session rollover.
        /// FE uses this to build the confirmation dialog.
        /// </summary>
        [HttpGet("{schoolId:guid}/rollover-preview")]
        //[UserPermissionFilter(ResourceType.Categorized, ParentPermission.School, PermissionActions.Edit)]
        public async Task<IActionResult> RolloverPreviewAsync(
            [FromRoute] Guid schoolId,
            [FromQuery] SchoolSessions newSession)
        {
            var query = new PreviewSchoolRollover.Query
            {
                SchoolId = schoolId,
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
                NewSession = newSession
            };

            var result = await _mediator.Send(query);
            return Respond(result);
        }

        /// <summary>
        /// End the current session (must be Term 3) and roll over to the next session's First Term.
        /// Optionally promotes students to their next class.
        /// </summary>
        [HttpPost("{schoolId:guid}/rollover-session")]
        //[UserPermissionFilter(ResourceType.Categorized, ParentPermission.School, PermissionActions.Edit)]
        public async Task<IActionResult> RolloverSessionAsync(
            [FromRoute] Guid schoolId,
            [FromBody] RollOverSchoolSession.Request command)
        {
            command.SchoolId = schoolId;
            command.AccountId = AccountId.GetValueOrDefault();
            command.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        [HttpPost("backfill-student-class-histories")]
        [ProducesResponseType(typeof(BackfillStudentClassHistories.Result), 200)]
        public async Task<IActionResult> BackfillStudentClassHistoriesAsync([FromBody] BackfillStudentClassHistories.Request command)
        {
            // Scope to the current account — you don't want this to run cross-tenant.
            command.AccountId = AccountId.GetValueOrDefault();

            var result = await _mediator.Send(command);
            return Respond(result);
        }

        /// <summary>
        /// Preview what will happen when advancing from the current term to the next.
        /// Returns students who need a stream picked at the destination term.
        /// </summary>
        [HttpGet("{schoolId:guid}/advance-term-preview")]
        //[UserPermissionFilter(ResourceType.Categorized, ParentPermission.School, PermissionActions.Edit)]
        public async Task<IActionResult> AdvanceTermPreviewAsync(
            [FromRoute] Guid schoolId,
            [FromQuery] SchoolTerms newTerm)
        {
            var query = new PreviewAdvanceTerm.Query
            {
                SchoolId = schoolId,
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
                NewTerm = newTerm
            };

            var result = await _mediator.Send(query);
            return Respond(result);
        }
    }
}
