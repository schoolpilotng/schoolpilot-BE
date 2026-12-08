using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.Remarks;
using SchoolPilot.Infrastructure.Queries.Remarks;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/grades")]
    [ApiController]
    public class RemarkController : BaseApiController
    {
        private readonly IMediator _mediator;
        public RemarkController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Route("remark-systems")]
        public async Task<IActionResult> GetRemarkSystemAsync([FromQuery] Guid classId)
        {
            var request = new GetRemarkSystemByClass.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                ClassId = classId
            };

            var result = await _mediator.Send(request);
            return Ok(result);
        }

        [HttpPost]
        [Route("save-remark-system")]
        public async Task<IActionResult> CreateRemarkSystemsAsync([FromBody] SaveRemarkSystem.Command request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(request);
            if (string.IsNullOrEmpty(result.Message))
            {
                return Ok(result);
            }

            return BadRequest(result);
        }
    }
}
