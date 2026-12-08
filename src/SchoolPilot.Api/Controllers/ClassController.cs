

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Api.Attributes;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.School;
using SchoolPilot.Infrastructure.Queries.Classes;
using SchoolPilot.Infrastructure.Queries.School;
using SchoolPilot.Infrastructure.Queries.Schools;
using StackExchange.Redis.Extensions.Core.Abstractions;
using System.Net;
using static SchoolPilot.Infrastructure.Queries.Classes.GetClassTerminalReportsPrint;
using FileResult = SchoolPilot.Api.HttpActionResults.FileResult;

namespace SchoolPilot.Api.Controllers
{

    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/class")]
    [ApiController]
    public class ClassController : BaseApiController
    {
        private readonly IMediator _mediator;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="mediator"></param>
        /// <param name="redisCache"></param>
        public ClassController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Route("")]
        public async Task<IActionResult> GetClassesAsync()
        {
            var query = new GetClasses.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("class-teacher-list")]
        public async Task<IActionResult> GetClassesTaughtByTeacherAsync()
        {
            var query = new GetClassesWhereTeacherIsFormTeacher.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("subject-teacher-list")]
        public async Task<IActionResult> GetSubjectsTaughtByTeacherInClassAsync([FromQuery] Guid classId)
        {
            var query = new GetSubjectsOfferedByClass.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
                ClassId = classId
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost]
        [Route("create-class")]
        public async Task<IActionResult> CreateClassesAsync([FromBody] CreateClass.Request query)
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

        [HttpPost]
        [Route("assign-form-teachers")]
        public async Task<IActionResult> AssignFormTeacherAsync([FromBody] AssignFormTeacher.Request query)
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

        [HttpPost]
        [Route("class-broadsheet")]
        public async Task<IActionResult> GetClassBroadsheetAsync([FromBody] GetClassBroadsheet.Query query)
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

        [HttpPost("class-broadsheet/print")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [SwaggerFileResponse(HttpStatusCode.OK, "File Response", null, "application/octet-stream")]
        public async Task<IActionResult> PrintInteractionsAsync([FromQuery] GetClassBroadsheetPrint.Query query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return new FileResult(result.Content, "application/pdf", "ClassBroadsheet.pdf", false);
        }

        [HttpPost]
        [Route("class-terminal-reports/print")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [SwaggerFileResponse(HttpStatusCode.OK, "File Response", null, "application/octet-stream")]
        public async Task<IActionResult> PrintClassTerminalReportsAsync([FromQuery] GetClassTerminalReportsPrint.Query query, 
            [FromBody] StudentIdsRequest? body = null)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            if (body?.StudentIds != null && body.StudentIds.Any())
                query.StudentIds = body.StudentIds;

            var result = await _mediator.Send(query);
            return new FileResult(
                result.Content,
                "application/pdf",
                $"Class_ReportCards_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
                false);
        }

        [HttpGet]
        [Route("my-form-teacher-classes")]
        public async Task<IActionResult> GetMyFormTeacherClassesAsync()
        {
            var query = new GetFormTeacherClasses.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserAffiliationId = await GetSingleUserAffiliationId(),
            };
            var result = await _mediator.Send(query);
            return Respond(result);
        }
    }
}
