using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Api.Attributes;
using SchoolPilot.Api.Filters;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities.Users;
using SchoolPilot.Infrastructure.Commands.Reports;
using SchoolPilot.Infrastructure.Queries.Results;
using StackExchange.Redis.Extensions.Core.Abstractions;
using System.Net;
using FileResult = SchoolPilot.Api.HttpActionResults.FileResult;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/reports")]
    [ApiController]
    public class ResultController : BaseApiController
    {
        private readonly IMediator _mediator;

        public ResultController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [Route("classes/{classId}/publish")]
        [ValidateModel]
        public async Task<IActionResult> PublishClassTerminalReportsAsync(
            [FromRoute] Guid classId,
            [FromBody] PublishClassTerminalReports.Command command)
        {
            command.AccountId = AccountId.GetValueOrDefault();
            command.UserId = UserId.GetValueOrDefault();
            command.ClassId = classId;

            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpPost]
        [Route("classes/{classId}/unpublish")]
        [ValidateModel]
        public async Task<IActionResult> UnpublishClassTerminalReportsAsync(
            [FromRoute] Guid classId,
            [FromBody] UnpublishClassTerminalReports.Command command)
        {
            command.AccountId = AccountId.GetValueOrDefault();
            command.UserId = UserId.GetValueOrDefault();
            command.ClassId = classId;

            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpGet]
        [Route("classes/{classId}/published-status")]
        public async Task<IActionResult> GetPublishedStatusAsync(
            [FromRoute] Guid classId,
            [FromQuery] SchoolSessions schoolSession,
            [FromQuery] SchoolTerms schoolTerm)
        {
            var query = new GetPublishedTerminalReportStatus.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                ClassId = classId,
                SchoolSession = schoolSession,
                SchoolTerm = schoolTerm,
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("my-children")]
        public async Task<IActionResult> GetMyChildrenPublishedReportsAsync()
        {
            var query = new GetMyChildrenPublishedReports.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault()
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("published/{reportId}")]
        public async Task<IActionResult> GetPublishedTerminalReportAsync([FromRoute] Guid reportId)
        {
            var query = new GetPublishedTerminalReport.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
                PublishedReportId = reportId
            };

            var result = await _mediator.Send(query);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpGet]
        [Route("published/{reportId}/download")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [SwaggerFileResponse(HttpStatusCode.OK, "File Response", null, "application/octet-stream")]
        public async Task<IActionResult> DownloadPublishedTerminalReportAsync([FromRoute] Guid reportId)
        {
            var query = new DownloadPublishedTerminalReport.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
                PublishedReportId = reportId
            };

            var result = await _mediator.Send(query);

            return new FileResult(
                result.Content,
                result.ContentType,
                result.FileName,
                false);
        }
    }
}