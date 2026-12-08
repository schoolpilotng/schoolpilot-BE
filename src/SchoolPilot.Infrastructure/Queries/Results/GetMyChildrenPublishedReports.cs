using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Infrastructure.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Results
{
    public static class GetMyChildrenPublishedReports
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }
        }

        public class Result
        {
            public List<ChildReportsDto> Children { get; set; } = new();
            public SchoolSessions? CurrentSchoolSession { get; set; }
            public SchoolTerms? CurrentSchoolTerm { get; set; }
            public string? CurrentSessionLabel { get; set; }
            public string? CurrentTermLabel { get; set; }
        }

        public class ChildReportsDto
        {
            public Guid StudentId { get; set; }
            public string FirstName { get; set; } = "";
            public string LastName { get; set; } = "";
            public string StudentName { get; set; } = "";
            public string AdmissionNumber { get; set; } = "";
            public string ClassName { get; set; } = "";
            public string ClassLevel { get; set; } = "";
            public string Gender { get; set; } = "";
            public string? PhotoUrl { get; set; }
            public string ResultStatus { get; set; } = "pending";
            public string? ResultNote { get; set; }
            public List<PublishedReportDto> Reports { get; set; } = new();
        }

        public class PublishedReportDto
        {
            public Guid ReportId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
            public string SchoolSessionLabel { get; set; } = "";
            public string SchoolTermLabel { get; set; } = "";
            public int Version { get; set; }
            public DateTime PublishedAt { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var userAffiliationId = await _readContext.UserAffiliations
                    .Where(x => x.AccountId == request.AccountId
                             && x.UserId == request.UserId
                             && !x.IsDeprecated)
                    .Select(x => (Guid?)x.Id)
                    .FirstOrDefaultAsync(ct);

                if (userAffiliationId == null)
                    return new Result();

                var studentIds = await _readContext.Students
                    .Where(g => g.AccountId == request.AccountId
                             && g.GuardianId == userAffiliationId
                             && !g.IsDeprecated)
                    .Select(g => g.Id)
                    .Distinct()
                    .ToListAsync(ct);

                if (!studentIds.Any())
                    return new Result();

                var students = await _readContext.Students
                    .Where(s => s.AccountId == request.AccountId
                             && studentIds.Contains(s.Id))
                    .Select(s => new
                    {
                        s.Id,
                        s.FirstName,
                        s.LastName,
                        s.StudentUniqueId,
                        s.Gender,
                        s.PhotoAssetId,
                        ClassName = s.StudentClassRoom != null
                            ? s.StudentClassRoom.ClassName
                            : "",
                        ClassLevel = s.StudentClassRoom != null
                            ? s.StudentClassRoom.ClassLevel.ToString()
                            : ""
                    })
                    .ToListAsync(ct);

                var photoAssetIds = students.Select(s => s.PhotoAssetId).ToList();
                var assetUrls = await AssetUrlResolver.ResolveAsync(
                    _readContext, request.AccountId, photoAssetIds, ct);

                var rawReports = await _readContext.PublishedTerminalReports
                    .Where(r => r.AccountId == request.AccountId
                             && studentIds.Contains(r.StudentId)
                             && !r.IsDeprecated)
                    .Select(r => new
                    {
                        r.Id,
                        r.StudentId,
                        r.SchoolSession,
                        r.SchoolTerm,
                        r.Version,
                        r.PublishedAt
                    })
                    .ToListAsync(ct);

                var reports = rawReports
                    .GroupBy(r => new { r.StudentId, r.SchoolSession, r.SchoolTerm })
                    .Select(g => g.OrderByDescending(x => x.Version).First())
                    .ToList();

                var schoolSettings = await _readContext.Schools
                    .Where(s => s.AccountId == request.AccountId && !s.IsDeprecated)
                    .Select(s => new
                    {
                        s.CurrentSessions,
                        s.CurrentTerm,
                    })
                    .FirstOrDefaultAsync(ct);

                var children = students.Select(s =>
                {
                    var studentReports = reports
                        .Where(r => r.StudentId == s.Id)
                        .OrderByDescending(r => r.PublishedAt)
                        .Select(r => new PublishedReportDto
                        {
                            ReportId = r.Id,
                            SchoolSession = r.SchoolSession,
                            SchoolTerm = r.SchoolTerm,
                            SchoolSessionLabel = r.SchoolSession.GetEnumDescription(),
                            SchoolTermLabel = r.SchoolTerm.GetEnumDescription(),
                            Version = r.Version,
                            PublishedAt = r.PublishedAt
                        })
                        .ToList();

                    bool isPublishedForCurrent;
                    if (schoolSettings?.CurrentSessions != null
                        && schoolSettings.CurrentTerm != null)
                    {
                        isPublishedForCurrent = studentReports.Any(r =>
                            r.SchoolSession == schoolSettings.CurrentSessions &&
                            r.SchoolTerm == schoolSettings.CurrentTerm);
                    }
                    else
                    {
                        isPublishedForCurrent = studentReports.Any();
                    }

                    return new ChildReportsDto
                    {
                        StudentId = s.Id,
                        FirstName = s.FirstName ?? "",
                        LastName = s.LastName ?? "",
                        StudentName = $"{s.LastName} {s.FirstName}".Trim(),
                        AdmissionNumber = s.StudentUniqueId ?? "",
                        ClassName = s.ClassName,
                        ClassLevel = s.ClassLevel,
                        Gender = s.Gender.ToString(),
                        PhotoUrl = s.PhotoAssetId.HasValue
                            && assetUrls.TryGetValue(s.PhotoAssetId.Value, out var url)
                                ? url
                                : null,
                        ResultStatus = isPublishedForCurrent ? "published" : "pending",
                        ResultNote = isPublishedForCurrent
                            ? null
                            : "Results for this term are still being compiled. Check back soon.",
                        Reports = studentReports
                    };
                }).ToList();

                return new Result
                {
                    Children = children,
                    CurrentSchoolSession = schoolSettings?.CurrentSessions,
                    CurrentSchoolTerm = schoolSettings?.CurrentTerm,
                    CurrentSessionLabel = schoolSettings?.CurrentSessions?.GetEnumDescription(),
                    CurrentTermLabel = schoolSettings?.CurrentTerm?.GetEnumDescription()
                };
            }
        }
    }
}