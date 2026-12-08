using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using Newtonsoft.Json;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Students
{
    public static class GetStudents
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public int Page { get; set; }

            public int PageLength { get; set; }

            public Guid? ClassId { get; set; }
        }

        public class Result : PagedResult<Model>
        {
        }

        public class Model
        {
            public Guid Id { get; set; }

            public Guid SchoolId { get; set; }

            public string SchoolName { get; set; }

            public string FirstName { get; set; }

            public string LastName { get; set; }

            public Gender Gender { get; set; }

            public StudentStatus Status { get; set; }

            public DateTime? CreatedOn { get; set; }

            public DateTime? ModifiedOn { get; set; }

            public string ClassName { get; set; }

            public Guid ClassId { get; set; }

            public string StudentUniqueId { get; set; }

            public StreamType? SeniorClassStream { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IMapper _mapper;

            public Handler(ReadSchoolPilotContext context, IMapper mapper)
            {
                _readContext = context;
                _mapper = mapper;
            }

            public async Task<Result> Handle(Query message, CancellationToken cancellationToken)
            {
                var query = from student in _readContext.Students
                            join school in _readContext.Schools on student.SchoolId equals school.Id
                            join classRm in _readContext.Classes on student.ClassRoomId equals classRm.Id
                            where student.AccountId == message.AccountId
                               && !student.IsDeprecated
                            select new Model
                            {
                                Id = student.Id,
                                SchoolId = student.SchoolId,
                                SchoolName = school.SchoolName,
                                FirstName = student.FirstName,
                                LastName = student.LastName,
                                Gender = student.Gender,
                                StudentUniqueId = student.StudentUniqueId,
                                CreatedOn = student.CreatedOn,
                                ModifiedOn = student.ModifiedOn,
                                Status = student.Status,
                                ClassId = classRm.Id,
                                ClassName = classRm.ClassName,
                                SeniorClassStream = student.SeniorClassStream,
                            };

                if (message.ClassId.HasValue)
                {
                    query = query.Where(m => m.ClassId == message.ClassId.Value);
                }

                query = query.OrderBy(m => m.FirstName);

                var result = await query.ToPageResultsAsync(message);

                return _mapper.Map<Result>(result);
            }
        }
    }
}