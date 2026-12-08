using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Helpers;
using System.Text.Json.Serialization;

namespace SchoolPilot.Infrastructure.Queries.Attendance
{
    public static class GetAttendanceSessions
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid? ClassId { get; set; }

            public int Page { get; set; }

            public int PageLength { get; set; }
        }

        public class Result : PagedResult<Model>
        {
        }

        public class Model
        {
            public Guid Id { get; set; }
            public Guid ClassId { get; set; }
            public string ClassName { get; set; } = string.Empty;
            public SchoolLevel ClassLevel { get; set; }
            public DateOnly AttendanceDate { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
            public SchoolSessions SchoolSessions { get; set; }
            public AttendanceType Type { get; set; }
            public AttendanceSessionStatus Status { get; set; }
            public int PresentCount { get; set; }
            public int AbsentCount { get; set; }
            public decimal AttendanceRate { get; set; }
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
                var query = from session in _readContext.AttendanceSessions
                            join classEntity in _readContext.Classes on session.ClassId equals classEntity.Id
                            where session.AccountId == message.AccountId
                                  && session.Status != AttendanceSessionStatus.Cancelled
                            select new
                            {
                                session,
                                classEntity,
                            };

                if (message.ClassId.HasValue && message.ClassId.Value != Guid.Empty)
                {
                    query = query.Where(q => q.session.ClassId == message.ClassId.Value);
                }

                var attendanceRecordsQuery = from s in query
                                             join records in _readContext.AttendanceRecords
                                                 on s.session.Id equals records.AttendanceSessionId into recordsGroup
                                             join summary in _readContext.AttendanceSummaries
                                             on new { SessionId = s.session.Id, Date = s.session.AttendanceDate }
                                             equals new { SessionId = summary.AttendanceSessionId, Date = summary.AttendanceDate } into summaryGroup
                                             from summary in summaryGroup.DefaultIfEmpty()
                                             select new Model
                                             {
                                                 Id = s.session.Id,
                                                 ClassId = s.session.ClassId,
                                                 ClassName = s.classEntity.ClassName ?? "Not available",
                                                 ClassLevel = s.session.Level,
                                                 AttendanceDate = s.session.AttendanceDate,
                                                 SchoolTerm = s.session.Term,
                                                 SchoolSessions = s.session.Sessions,
                                                 Type = s.session.Type,
                                                 Status = s.session.Status,
                                                 PresentCount = recordsGroup.Count(r => r.Status == AttendanceStatus.Present),
                                                 AbsentCount = recordsGroup.Count(r => r.Status == AttendanceStatus.Absent),
                                                 AttendanceRate = summary != null ? summary.AttendanceRate : 0
                                             };

                var orderedQuery = attendanceRecordsQuery.OrderByDescending(x => x.AttendanceDate);

                var result = await orderedQuery.ToPageResultsAsync(message);

                return _mapper.Map<Result>(result);
            }
        }
    }
}