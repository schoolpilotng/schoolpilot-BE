

using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Students
{
    public static class GetStudentById
    {
        public class Query : IRequest<Result>
        {
            public Guid Id { get; set; }

            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        public class Result
        {
            public Guid Id { get; set; }
            public Guid SchoolId { get; set; }
            public string SchoolName { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string Gender { get; set; }
            public string Status { get; set; }
            public DateTime? CreatedOn { get; set; }
            public DateTime? ModifiedOn { get; set; }
            public Guid ClassRoomId { get; set; }
            public string ClassName { get; set; }
            public DateTime? DateOfBirth { get; set; }
            public AddressDto Address { get; set; }

            public Guid? GuardianId { get; set; }

            public string GuardianFirstName { get; set; }

            public string GuardianLastName { get; set; }

            public string GuardianRelationship {  get; set; }

            public string? PhotoUrl { get; set; }

            public StreamType? SeniorClassStream { get; set; }
            public string? SeniorClassStreamName { get; set; }
        }

        public class AddressDto
        {
            public string AddressLine1 { get; set; }

            public string? Lga { get; set; }
            public string? State { get; set; }
            public string Country { get; set; }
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
                var student = await (from s in _readContext.Students
                                     join school in _readContext.Schools on s.SchoolId equals school.Id
                                     join classRm in _readContext.Classes on s.ClassRoomId equals classRm.Id
                                     join addr in _readContext.Addresses on s.StudentAddress_Id equals addr.Id into addrJoin
                                     from addr in addrJoin.DefaultIfEmpty()
                                     join photo in _readContext.StoredFilesMetadatas on s.PhotoAssetId equals photo.Id into photoJoin
                                     from photo in photoJoin.DefaultIfEmpty()
                                     join guardian in _readContext.UserAffiliations on s.GuardianId equals guardian.Id into guardianJoin
                                     from guardian in guardianJoin.DefaultIfEmpty()
                                     where s.Id == message.Id
                                         && s.AccountId == message.AccountId
                                         && !s.IsDeprecated
                                     select new Result
                                     {
                                         Id = s.Id,
                                         SchoolId = s.SchoolId,
                                         SchoolName = school.SchoolName,
                                         FirstName = s.FirstName,
                                         LastName = s.LastName,
                                         Gender = s.Gender.GetEnumDescription(),
                                         Status = s.Status.GetEnumDescription(),
                                         CreatedOn = s.CreatedOn,
                                         ModifiedOn = s.ModifiedOn,
                                         ClassRoomId = s.ClassRoomId,
                                         ClassName = classRm.ClassName,
                                         DateOfBirth = s.DateOfBirth,
                                         SeniorClassStream = s.SeniorClassStream,
                                         SeniorClassStreamName = s.SeniorClassStream != null ? s.SeniorClassStream.Value.GetEnumDescription() : null,
                                         Address = new AddressDto
                                         {
                                             AddressLine1 = addr.AddressLine1,
                                             State = addr.State,
                                             Lga = addr.Lga,
                                             Country = addr.Country
                                         },
                                         PhotoUrl = photo != null ? photo.PublicUrl : null,
                                         GuardianId = guardian.UserId,
                                         GuardianFirstName = guardian != null ? guardian.FirstName : string.Empty,
                                         GuardianLastName = guardian != null ? guardian.LastName : string.Empty,
                                         GuardianRelationship = guardian != null ? s.GuardianRelationship.GetEnumDescription() : GuardianStudentRelationship.None.GetEnumDescription(),
                                     }).FirstOrDefaultAsync(cancellationToken);

                return _mapper.Map<Result>(student);
            }
        }
    }
}
