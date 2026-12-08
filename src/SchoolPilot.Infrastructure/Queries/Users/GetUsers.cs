using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Helpers;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Queries.Users
{
    public static class GetUsers
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public int Page { get; set; }

            public int PageLength { get; set; }

            public UserRole? Role { get; set; }

            public bool ExcludeAssignedTeachers { get; set; } = false;
        }

        public class Result : PagedResult<Model>
        {
        }

        public class Model
        {
            public Guid Id { get; set; }

            public Guid? SchoolId { get; set; }

            public string SchoolName { get; set; }

            public string FirstName { get; set; }

            public string LastName { get; set; }

            public string Email { get; set; }

            public Gender? Gender { get; set; }

            public UserRole Role { get; set; }

            public UserStatus Status { get; set; }

            public DateTime? CreatedOn { get; set; }

            public DateTime? ModifiedOn { get; set; }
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
                var query = from userAff in _readContext.UserAffiliations
                            join school in _readContext.Schools on userAff.SchoolId equals school.Id
                            join role in _readContext.UserAffiliationRoles on userAff.Id equals role.UserAffiliationId
                            where userAff.AccountId == message.AccountId
                            && userAff.UserId != message.UserId
                                  && !userAff.IsDeprecated
                                  orderby userAff.LastName
                            select new Model
                            {
                                Id = userAff.UserId,
                                SchoolId = userAff.SchoolId,
                                SchoolName = school.SchoolName,
                                FirstName = userAff.FirstName,
                                LastName = userAff.LastName,
                                Email = userAff.Email,
                                Role = role.Role,
                                Gender = userAff.Gender,
                                CreatedOn = userAff.CreatedOn,
                                ModifiedOn = userAff.ModifiedOn,
                                Status = userAff.Status
                            };

                if (message.Role.HasValue)
                {
                    query = query.Where(u => u.Role == message.Role.Value);
                }

                var result = await query.ToPageResultsAsync(message);

                return _mapper.Map<Result>(result);
            }
        }
    }
}