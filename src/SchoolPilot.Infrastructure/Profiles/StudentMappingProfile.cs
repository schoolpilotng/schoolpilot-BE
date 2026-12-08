

using AutoMapper;
using JetBrains.Annotations;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Infrastructure.AutoMapper;
using SchoolPilot.Infrastructure.Commands.Students;
using SchoolPilot.Infrastructure.Queries.Students;

namespace SchoolPilot.Infrastructure.Profiles
{
    [UsedImplicitly]
    public class StudentMappingProfile : Profile
    {
        public StudentMappingProfile()
        {
            CreateMap<CreateStudent.StudentModel, Student>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountId, opt => opt.Ignore())
                .ForMember(dest => dest.SchoolId, opt => opt.Ignore())
                .ForMember(dest => dest.SchoolLocationId, opt => opt.Ignore())
                .ForMember(dest => dest.StudentAddress_Id, opt => opt.Ignore())
                .IgnoreNotAutoMappedAttributes();


            CreateMap<CreateStudent.StudentAddressModel, Address>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.IsValidated, opt => opt.Ignore())
                .ForMember(dest => dest.Latitude, src => src.Ignore())
                .ForMember(dest => dest.Longitude, src => src.Ignore());

            CreateMap<PagedResult<GetStudents.Model>, GetStudents.Result>();

            CreateMap<Address, CreateStudent.StudentAddressChanges>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());     

            CreateMap<CreateStudent.StudentAddressModel, CreateStudent.StudentAddressChanges>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AddressLine1, opt => opt.MapFrom(src => src.AddressLine1))
                .ForMember(dest => dest.State, opt => opt.MapFrom(src => src.State))
                .ForMember(dest => dest.Country, opt => opt.MapFrom(src => src.Country));

            CreateMap<CreateStudent.StudentModel, CreateStudent.StudentChanges>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.LastName))
                .ForMember(dest => dest.DateOfBirth, opt => opt.MapFrom(src => src.DateOfBirth))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender))
                .ForMember(dest => dest.StudentLocation, opt => opt.MapFrom(src => src.StudentLocation))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address));

            CreateMap<UpdateStudent.Request, Student>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.AccountId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedOn, opt => opt.Ignore())
            .ForMember(dest => dest.ModifiedOn, opt => opt.Ignore())
            .ForMember(dest => dest.IsDeprecated, opt => opt.Ignore());
        }
    }
}
