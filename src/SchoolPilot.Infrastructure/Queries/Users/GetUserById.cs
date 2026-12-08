using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Users
{
    public static class GetUserById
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
            public Guid? SchoolId { get; set; }
            public string SchoolName { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }

            public string Email { get; set; }
            public Gender? Gender { get; set; }
            public UserStatus Status { get; set; }

            public UserRole Role { get; set; }
            public DateTime? DateOfBirth { get; set; }
            public AddressDto Address { get; set; }

            public PhoneNumberDto? PhoneNumber { get; set; }

            public string? PhotoUrl { get; set; }
        }

        public class AddressDto
        {
            public string AddressLine1 { get; set; }
            public string? State { get; set; }

            public string? Lga { get; set; }
            public string Country { get; set; }
        }

        public class PhoneNumberDto
        {
            public string Number { get; set; }

            public PhoneType PhoneType { get; set; }

            public string Extension { get; set; }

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
                var userDetails = await (from userAff in _readContext.UserAffiliations
                                         join school in _readContext.Schools on userAff.SchoolId equals school.Id
                                         where !school.IsDeprecated
                                         join userAffRole in _readContext.UserAffiliationRoles on userAff.Id equals userAffRole.UserAffiliationId into userAffRoleGroup
                                         from userAffRole in userAffRoleGroup.DefaultIfEmpty()
                                         join role in _readContext.Roles on userAffRole.Role equals role.Name into roleGroup
                                         from role in roleGroup.DefaultIfEmpty()
                                         join addr in _readContext.Addresses on userAff.Address_Id equals addr.Id into addressJoin
                                         from addr in addressJoin.DefaultIfEmpty()
                                         join mobilePhone in _readContext.PhoneNumbers on userAff.MobilePhone_Id equals mobilePhone.Id into mobilePhoneJoin
                                         from mobilePhone in mobilePhoneJoin.DefaultIfEmpty()
                                         join photo in _readContext.StoredFilesMetadatas on userAff.ProfilePictureId equals photo.Id into photoJoin
                                         from photo in photoJoin.DefaultIfEmpty()
                                         where userAff.UserId == message.Id
                                         && userAff.AccountId == message.AccountId
                                         && !userAff.IsDeprecated
                                         select new Result
                                         {
                                             Id = userAff.Id,
                                             SchoolId = userAff.SchoolId,
                                             SchoolName = school.SchoolName,
                                             FirstName = userAff.FirstName,
                                             LastName = userAff.LastName,
                                             Email = userAff.Email,
                                             Gender = userAff.Gender,
                                             Status = userAff.Status,
                                             Role = userAffRole != null ? (UserRole)userAffRole.Role : UserRole.None, 
                                             Address = new AddressDto
                                             {
                                                 AddressLine1 = addr.AddressLine1,
                                                 State = addr.State,
                                                 Lga = addr.Lga,
                                                 Country = addr.Country
                                             },
                                             PhoneNumber = mobilePhone != null ? new PhoneNumberDto
                                             {
                                                 Number = mobilePhone.Number,
                                                 PhoneType = mobilePhone.Type,
                                                 Extension = mobilePhone.Extension,
                                                 Country = mobilePhone.Country
                                             } : null,
                                             PhotoUrl = photo != null ? photo.PublicUrl : null
                                         }).FirstOrDefaultAsync(cancellationToken);

                return _mapper.Map<Result>(userDetails);
            }
        }
    }
}

