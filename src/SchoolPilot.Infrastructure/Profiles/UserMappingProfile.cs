

using AutoMapper;
using JetBrains.Annotations;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Entities;
using SchoolPilot.Infrastructure.Commands.Users;
using SchoolPilot.Infrastructure.Helpers;
using SchoolPilot.Infrastructure.Queries.Accounts;
using SchoolPilot.Infrastructure.Queries.Users;

namespace SchoolPilot.Infrastructure.Profiles
{
    [UsedImplicitly]

    public class UserMappingProfile : Profile
    {
        public UserMappingProfile()
        {
            CreateMap<PermissionModel, GetAllPermissions.Model>();

            CreateMap<PermissionModel, GetUserRegularPermissions.Model>();

            CreateMap<UserAffiliation, GetUserAffiliations.Affiliation>();

            CreateMap<CreateUser.StaffModel, User>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.LoginId, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeprecated, opt => opt.Ignore())
                .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role));

            CreateMap<CreateUser.StaffModel, UserAffiliation>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.SchoolId, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.Address, opt => opt.Ignore())
                .ForMember(dest => dest.Address_Id, opt => opt.Ignore())
                .ForMember(dest => dest.MobilePhone, opt => opt.Ignore())
                .ForMember(dest => dest.MobilePhone_Id, opt => opt.Ignore());

            CreateMap<CreateUser.AddressModel, Address>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            CreateMap<CreateUser.PhoneNumberModel, PhoneNumber>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .ForMember(dest => dest.Type, opt => opt.MapFrom(src => src.PhoneType));

            CreateMap<CreateUser.LocationModel, UserLocation>()
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.AgencyLocationId, opt => opt.MapFrom(src => src.Id));

            CreateMap<PagedResult<GetUsers.Model>, GetUsers.Result>();
        }
    }
}
