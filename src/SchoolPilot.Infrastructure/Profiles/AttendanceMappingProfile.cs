

using AutoMapper;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Infrastructure.Queries.Attendance;

namespace SchoolPilot.Infrastructure.Profiles
{
    public class AttendanceMappingProfile : Profile
    {
        public AttendanceMappingProfile()
        {
            CreateMap<PagedResult<GetAttendanceSessions.Model>, GetAttendanceSessions.Result>();

            CreateMap<PagedResult<GetAttendanceSessions.Model>, GetAttendanceSessions.Result>();
        }
    }
}
