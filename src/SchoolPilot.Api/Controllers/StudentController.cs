using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Api.Filters;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.School;
using SchoolPilot.Infrastructure.Commands.Students;
using SchoolPilot.Infrastructure.Queries.Classes;
using SchoolPilot.Infrastructure.Queries.Schools;
using SchoolPilot.Infrastructure.Queries.Students;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/students")]
    [ApiController]
    public class StudentController : BaseApiController
    {
        private readonly IMediator _mediator;

        public StudentController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Route("")]
        public async Task<IActionResult> GetStuentsAsync([FromQuery] GetStudents.Query query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("{id}")]
        public async Task<IActionResult> GetStudentByIdAsync([FromRoute] Guid id)
        {
            var query = new GetStudentById.Query()
            {
                Id = id,
                AccountId = AccountId.GetValueOrDefault()
            };

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPut]
        [Route("{id}")]
        public async Task<IActionResult> UpdateStudentAsync([FromBody] UpdateStudent.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();
            var result = await _mediator.Send(request);
            return Ok(result);
        }

        [HttpPost]
        [Route("create")]
        public async Task<IActionResult> CreateStudentAsync([FromBody] CreateStudent.Request query)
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

        [HttpPost("bulk-create")]
        public async Task<IActionResult> BulkCreate([FromBody] CreateStudentsBulk.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(request);
            return StatusCode((int)result.Status, result);
        }

        [HttpPost]
        [Route("save-scores")]
        public async Task<IActionResult> SaveStudentscores([FromBody] SaveStudentscores.Command query)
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
        [Route("get-scores")]
        public async Task<IActionResult> GetClassStudentScoreAsync([FromQuery] GetClassStudentScore.Request query)
        {
            query.AccountId = AccountId.GetValueOrDefault();
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet]
        [Route("affective-skills")]
        public async Task<IActionResult> GetClassAffectiveSkillsAsync([FromQuery] Guid classId)
        {
            var query = new GetStudentAffectiveSkills.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                ClassId = classId
            };

            var result = await _mediator.Send(query);
            if (string.IsNullOrEmpty(result.Message))
                return Ok(result);

            return BadRequest(result);
        }

        [HttpGet]
        [Route("students-by-class-session-term")]
        public async Task<IActionResult> GetStudentsByClassSessionTermAsync([FromQuery] Guid classId, [FromQuery] SchoolSessions schoolSession, [FromQuery] SchoolTerms schoolTerm)
        {
            if (classId == Guid.Empty)
                return BadRequest("classId is required.");

            var query = new GetClassStudentsForSessionTerm.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                UserId = UserId.GetValueOrDefault(),
                ClassId = classId,
                SchoolSession = schoolSession,
                SchoolTerm = schoolTerm
            };

            var result = await _mediator.Send(query);

            if (string.IsNullOrEmpty(result.Message))
                return Ok(result);

            return BadRequest(result);
        }

        [HttpPost]
        [Route("affective-skills/bulk")]
        public async Task<IActionResult> BulkUpsertAffectiveSkillsAsync([FromBody] BulkUpsertStudentAffectiveSkills.Request request)
        {
            request.AccountId = AccountId.GetValueOrDefault();
            request.UserId = UserId.GetValueOrDefault();

            var result = await _mediator.Send(request);
            if (string.IsNullOrEmpty(result.Message))
                return Ok(result);

            return BadRequest(result);
        }

        [HttpGet]
        [Route("students-by-class")]
        public async Task<IActionResult> GetStudentsByClassAsync([FromQuery] Guid classId)
        {
            var query = new GetStudentsByClass.Query
            {
                AccountId = AccountId.GetValueOrDefault(),
                ClassId = classId
            };

            var result = await _mediator.Send(query);

            if (string.IsNullOrEmpty(result.Message))
                return Ok(result);

            return BadRequest(result);
        }
    }
}