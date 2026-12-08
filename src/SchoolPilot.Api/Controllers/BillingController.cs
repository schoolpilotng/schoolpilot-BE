

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.Billing;
using SchoolPilot.Infrastructure.Queries.Billing;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/Billing")]
    [ApiController]
    public class BillingController : BaseApiController
    {
        private readonly IMediator _mediator;
        public BillingController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet("payment-reference")]
        public async Task<IActionResult> GetPaymentReferenceAsync()
        {
            var request = new GetOrCreatePaymentReference.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
            };

            var result = await Mediator.Send(request);

            if (string.IsNullOrEmpty(result.ReferenceCode))
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("submit-proof")]
        public async Task<IActionResult> SubmitPaymentProofAsync(
            [FromBody] SubmitPaymentProof.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();

            var result = await Mediator.Send(request);

            if (!string.IsNullOrEmpty(result.Message) &&
                result.Message.Contains("Invalid", StringComparison.OrdinalIgnoreCase))
                return BadRequest(result);

            if (!string.IsNullOrEmpty(result.Message) &&
                result.Message.Contains("already", StringComparison.OrdinalIgnoreCase))
                return BadRequest(result);

            return StatusCode(201, result);
        }

        [HttpGet("submissions")]
        public async Task<IActionResult> GetSubmissionsAsync(
           [FromQuery] PaymentSubmissionStatus? status,
           [FromQuery] bool all = false)
        {
            var request = new GetPendingPaymentSubmissions.Query
            {
                AdminUserId = UserId.GetValueOrDefault(),
                AccountId = AccountId.GetValueOrDefault(),
                Status = status,
                AllAccounts = all,
            };

            var result = await Mediator.Send(request);
            return Ok(result);
        }

        [HttpPost("submissions/{id:guid}/review")]
        public async Task<IActionResult> ReviewSubmissionAsync(
            [FromRoute] Guid id,
            [FromBody] ReviewPaymentSubmission.Request body)
        {
            body.AdminUserId = UserId.GetValueOrDefault();
            body.SubmissionId = id;

            var result = await Mediator.Send(body);

            if (!string.IsNullOrEmpty(result.Message) &&
                result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                return NotFound(result);

            if (!string.IsNullOrEmpty(result.Message) &&
                result.Message.Contains("already", StringComparison.OrdinalIgnoreCase))
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("current-state")]
        public async Task<IActionResult> GetCurrentBillingStateAsync()
        {
            var query = new GetCurrentBillingState.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
            };

            var result = await Mediator.Send(query);
            return Ok(result);
        }
    }
}
