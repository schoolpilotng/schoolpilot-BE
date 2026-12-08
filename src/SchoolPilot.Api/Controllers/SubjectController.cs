

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.School;
using SchoolPilot.Infrastructure.Commands.Subjects;
using SchoolPilot.Infrastructure.Queries.Schools;
using SchoolPilot.Infrastructure.Queries.Subjects;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/subjects")]
    [ApiController]
    public class SubjectController : BaseApiController
    {
        private readonly IMediator _mediator;
        public SubjectController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Route("")]
        public async Task<IActionResult> GetStudentsAsync([FromQuery] int level, [FromQuery] int page, [FromQuery] int pageLength)
        {
            var request = new GetSubjects.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                Level = (SchoolLevel)level,
                Page = page,
                PageLength = pageLength
            };

            var result = await Mediator.Send(request);
            return Ok(result);
        }

        [HttpPost]
        [Route("assign-subjects-to-class")]
        public async Task<IActionResult> CreateSubjectAsync([FromBody] AssignSubjectsToClass.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();

            var result = await Mediator.Send(request);
            if (string.IsNullOrEmpty(result.Message))
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpGet]
         [Route("get-class-subjects")]
        public async Task<IActionResult> GetClassSubjectsAsync([FromQuery] Guid classId)
        {
            var request = new GetClassSubjects.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
                ClassId = classId
            };

            var result = await Mediator.Send(request);
            return Ok(result);
        }

        [HttpGet]
        [Route("subject-alloc")]
        public async Task<IActionResult> GetStudentsForSubjectAllocationAsync([FromQuery] int level, [FromQuery] int page, [FromQuery] int pageLength)
        {
            var request = new GetSubjectsForSubjectAllocation.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                Level = (SchoolLevel)level,
                Page = page,
                PageLength = pageLength
            };

            var result = await Mediator.Send(request);
            return Ok(result);
        }

        [HttpGet]
        [Route("assign-subjects-list")]
        public async Task<IActionResult> GetSubjectTeacherAssignmentsAsync()
        {
            var request = new GetSubjectTeacherAssignments.Request
            {
                AccountId = AccountId.GetValueOrDefault(),
            };

            var result = await Mediator.Send(request);
            return Ok(result);
        }

        //[HttpPost]
        //[Route("assign-subjects")]
        //public async Task<IActionResult> AssignTeacherToSubjectClassAsync([FromBody] AssignTeacherToSubjectClass.Request request)
        //{
        //    request.AccountId = AccountId.GetValueOrDefault();
        //    //request.UserId = UserId.GetValueOrDefault();

        //    var result = await Mediator.Send(request);
        //    if (string.IsNullOrEmpty(result.Message))
        //    {
        //        return Ok(result);
        //    }

        //    return BadRequest(result);
        //}

        [HttpPost]
        [Route("create-default-assessment")]
        public async Task<IActionResult> CreateSubjectAssessmentAsync([FromBody] CreateDefaultSubjectAssessments.Command request)
        {
            request.AccountId = AccountId.GetValueOrDefault();

            var result = await Mediator.Send(request);
            if (string.IsNullOrEmpty(result.ErrorMessage))
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        //[HttpGet]
        //[Route("assessment-list")]
        //public async Task<IActionResult> GetSubjectAssessmentsAsync()
        //{
        //    var request = new GetSubjectAssessments.Request
        //    {
        //        AccountId = AccountId.GetValueOrDefault(),
        //    };

        //    var result = await Mediator.Send(request);
        //    return Ok(result);
        //}
    }
}
