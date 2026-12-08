

using AutoMapper;
using JetBrains.Annotations;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Infrastructure.AutoMapper;
using SchoolPilot.Infrastructure.Commands.School;
using SchoolPilot.Infrastructure.Queries.Subjects;
using SchoolPilot.Infrastructure.Queries.Users;
using static SchoolPilot.Infrastructure.Commands.School.CreateSchoolAccount;

namespace SchoolPilot.Infrastructure.Profiles
{
    [UsedImplicitly]
    public class SchoolMappingProfile : Profile
    {
        public SchoolMappingProfile()
        {
            CreateMap<CreateSchoolAccount.SchoolModel, BaseSchool>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId , opt => opt.Ignore())
                .ForMember(dest => dest.IsDisabled, opt => opt.Ignore())
                .IgnoreNotAutoMappedAttributes();

            CreateMap<CreateSchoolAccount.LocationModel, SchoolLocation>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .ForMember(dest => dest.SchoolId, opt => opt.Ignore())
                .ForMember(dest => dest.School, opt => opt.Ignore())
                .ForMember(dest => dest.IsDisabled, opt => opt.Ignore())
                .IgnoreNotAutoMappedAttributes();

            CreateMap<CreateSchoolAccount.AddressModelWithRequiredFields, Address>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.IsValidated, opt => opt.Ignore())
                .ForMember(dest => dest.Latitude, src => src.Ignore())
                .ForMember(dest => dest.Longitude, src => src.Ignore());

            CreateMap<CreateSchoolAccount.PhoneNumberModel, PhoneNumber>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .IgnoreNotAutoMappedAttributes();

            CreateMap<PhoneNumberModel, PhoneNumber>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .IgnoreNotAutoMappedAttributes();

            CreateMap<PagedResult<GetSubjects.ClassSubjectsDto>, GetSubjects.Result>();

            CreateMap<PagedResult<GetSubjectsForSubjectAllocation.SubjectModel>, GetSubjectsForSubjectAllocation.Result>();

        }
    }
}
