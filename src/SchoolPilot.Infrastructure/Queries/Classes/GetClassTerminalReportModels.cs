using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using SchoolPilot.Print.Model;
using System.Globalization;

namespace SchoolPilot.Infrastructure.Queries.Classes
{
    public static class GetClassTerminalReportModels
    {
        public class Query : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
            public List<Guid>? StudentIds { get; set; }
        }

        public class Result
        {
            public Guid SchoolId { get; set; }
            public Guid ClassId { get; set; }
            public string ClassName { get; set; } = "";

            /// <summary>
            /// True when this term is at/past the school's stream-selection threshold.
            /// False = "general exposure" term (everyone takes the full menu).
            /// </summary>
            public bool StreamsAreActive { get; set; }

            public List<ReportModel> Reports { get; set; } = new();
        }

        public class ReportModel
        {
            public Guid StudentId { get; set; }
            public TerminalReportPrintModel Model { get; set; } = new();
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;
            private readonly ISubjectHelper _subjectHelper;
            private readonly IResultHelper _resultHelper;

            public Handler(ReadSchoolPilotContext context, ISubjectHelper subjectHelper, IResultHelper resultHelper)
            {
                _context = context;
                _subjectHelper = subjectHelper;
                _resultHelper = resultHelper;
            }

            private static string OrdinalSuffix(int n)
            {
                if (n <= 0) return "";

                int lastTwo = n % 100;
                if (lastTwo >= 11 && lastTwo <= 13) return "th";

                return (n % 10) switch
                {
                    1 => "st",
                    2 => "nd",
                    3 => "rd",
                    _ => "th"
                };
            }

            private static string FormatNextTermBegins(DateTime? date)
            {
                if (!date.HasValue) return "";

                var d = date.Value;

                var day = d.Day;
                var suffix = OrdinalSuffix(day);
                var monthName = d.ToString("MMMM", CultureInfo.InvariantCulture);
                var year = d.Year;

                return $"{day}{suffix} {monthName}, {year}";
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var classInfo = await _context.Classes
                    .Where(c => c.Id == request.ClassId)
                    .Select(c => new
                    {
                        c.ClassName,
                        c.ClassLevel,
                        c.UserAffiliationId,
                        c.AccountId,
                        c.SchoolId
                    })
                    .FirstAsync(ct);

                // ── FIX: load the full BaseSchool entity so it can be passed
                //         to _subjectHelper.CanStudentChooseStream(school, ...).
                //         An anonymous projection would fail to compile there.
                var school = await _context.Schools
                    .FirstOrDefaultAsync(s =>
                        s.AccountId == request.AccountId &&
                        !s.IsDeprecated,
                        ct);

                if (school == null)
                    throw new Exception("School not found.");

                var schoolLocation = await _context.SchoolLocations
                    .Where(loc => loc.SchoolId == school.Id &&
                                  loc.AccountId == request.AccountId)
                    .FirstOrDefaultAsync(ct);

                Address? schoolAddress = null;
                if (schoolLocation?.Address_Id != null)
                {
                    schoolAddress = await _context.Addresses
                        .FirstOrDefaultAsync(a => a.Id == schoolLocation.Address_Id &&
                                                  a.AccountId == request.AccountId, ct);
                }

                string BuildFullAddress(Address? a)
                {
                    if (a == null) return "";

                    var parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(a.AddressLine1)) parts.Add(a.AddressLine1);
                    if (!string.IsNullOrWhiteSpace(a.AddressLine2)) parts.Add(a.AddressLine2);
                    if (!string.IsNullOrWhiteSpace(a.City)) parts.Add(a.City);
                    if (!string.IsNullOrWhiteSpace(a.State)) parts.Add(a.State);
                    if (!string.IsNullOrWhiteSpace(a.Country)) parts.Add(a.Country);

                    return string.Join(", ", parts);
                }

                var schoolAddressText = BuildFullAddress(schoolAddress);

                var formTeacher = await _context.UserAffiliations
                    .Where(ua => ua.UserId == classInfo.UserAffiliationId)
                    .Select(ua => new
                    {
                        UserId = ua.UserId,
                        FirstName = ua.FirstName ?? ua.User.FirstName,
                        LastName = ua.LastName ?? ua.User.LastName,
                        SignatureFileId = ua.User.SignatureFileId
                    })
                    .FirstOrDefaultAsync(ct);

                var headTeacher = await _context.Users
                    .Where(u => u.Role == UserRole.Admin)
                    .Select(u => new
                    {
                        u.FirstName,
                        u.LastName,
                        u.SignatureFileId
                    })
                    .FirstOrDefaultAsync(ct);

                var studentIdsInClass = await ClassRosterHelper.GetStudentIdsInClassAsync(
                    _context,
                    request.AccountId,
                    request.ClassId,
                    request.SchoolSession,
                    request.SchoolTerm,
                    ct);

                if (!studentIdsInClass.Any())
                    throw new Exception("No students found in this class for the given session/term.");

                var allClassStudents = await _context.Students
                    .Where(s => studentIdsInClass.Contains(s.Id) && !s.IsDeprecated)
                    .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                    .Select(s => new
                    {
                        s.Id,
                        s.FirstName,
                        s.LastName,
                        s.PhotoAssetId,
                        s.ClassRoomId,
                        s.StudentUniqueId,
                        s.AccountId,
                        s.ReligiousSubject,
                        s.LanguageSubject,
                        s.SeniorClassStream
                    })
                    .ToListAsync(ct);

                var requestedIds = request.StudentIds != null && request.StudentIds.Any()
                    ? new HashSet<Guid>(request.StudentIds)
                    : null;

                var studentsToReport = requestedIds == null
                    ? allClassStudents
                    : allClassStudents.Where(s => requestedIds.Contains(s.Id)).ToList();

                if (!studentsToReport.Any())
                    throw new Exception("None of the requested students are in this class.");

                var studentIdsToReport = studentsToReport.Select(s => s.Id).ToList();

                var affectiveSkills = await _context.StudentAffectiveSkills
                    .Where(x => x.AccountId == request.AccountId &&
                                studentIdsToReport.Contains(x.StudentId) &&
                                !x.IsDeprecated)
                    .ToDictionaryAsync(x => x.StudentId, ct);

                var classSubjects = await _context.ClassSubjects
                    .Where(cs => cs.AccountId == request.AccountId &&
                                 cs.ClassRoomId == request.ClassId)
                    .ToListAsync(ct);

                if (!classSubjects.Any())
                    throw new Exception("No subjects assigned to this class");

                var allSubjects = classSubjects
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .OrderBy(s => s.ToString())
                    .ToList();

                var normalizedClassName = (classInfo.ClassName ?? string.Empty)
                        .Replace(" ", string.Empty)
                        .Replace(".", string.Empty)
                        .ToUpperInvariant();

                bool isSeniorClass =
                    normalizedClassName.StartsWith("SS1") ||
                    normalizedClassName.StartsWith("SS2") ||
                    normalizedClassName.StartsWith("SS3") ||
                    normalizedClassName.StartsWith("SSS1") ||
                    normalizedClassName.StartsWith("SSS2") ||
                    normalizedClassName.StartsWith("SSS3");

                // ── Is stream active for THIS term, per this school's config? ──
                bool streamsActive = isSeniorClass &&
                    _subjectHelper.CanStudentChooseStream(
                        school,                    // now a BaseSchool ✅
                        classInfo.ClassName,
                        request.SchoolTerm);

                var coreSubjects = classSubjects
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Core)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var scienceSubjects = classSubjects
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Elective &&
                                 cs.ApplicableStream == StreamType.Science)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var artsSubjects = classSubjects
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Elective &&
                                 cs.ApplicableStream == StreamType.Arts)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var commercialSubjects = classSubjects
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Elective &&
                                 cs.ApplicableStream == StreamType.Commercial)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var religiousSubjectSet = new HashSet<AcademicSubjects>
                {
                    AcademicSubjects.ChristianReligiousKnowledge,
                    AcademicSubjects.IslamicReligiousKnowledge
                };

                var languageSubjectSet = new HashSet<AcademicSubjects>
                {
                    AcademicSubjects.IgboLanguage,
                    AcademicSubjects.HausaLanguage,
                    AcademicSubjects.YorubaLanguage
                };

                var scores = await _context.StudentScores
                    .Where(ss => ss.AccountId == request.AccountId &&
                                 ss.ClassId == request.ClassId &&
                                 ss.SchoolSession == request.SchoolSession &&
                                 ss.SchoolTerm == request.SchoolTerm)
                    .Include(ss => ss.AssessmentScores)
                    .ThenInclude(a => a.SubjectAssessment)
                    .ToListAsync(ct);

                var subjectIdToAcademicSubject = classSubjects
                    .ToDictionary(cs => cs.Id, cs => cs.Subject);

                var sessionIds = await _context.AttendanceSessions
                    .Where(s => s.AccountId == request.AccountId
                             && s.ClassId == request.ClassId
                             && s.Term == request.SchoolTerm
                             && s.Sessions == request.SchoolSession
                             && s.Status != AttendanceSessionStatus.Cancelled)
                    .Select(s => s.Id)
                    .ToListAsync(ct);

                var totalSessions = sessionIds.Count;

                var presentCountsByStudent = await _context.AttendanceRecords
                    .Where(r => sessionIds.Contains(r.AttendanceSessionId)
                             && r.Status == AttendanceStatus.Present)
                    .GroupBy(r => r.StudentId)
                    .Select(g => new { StudentId = g.Key, PresentCount = g.Count() })
                    .ToDictionaryAsync(x => x.StudentId, x => x.PresentCount, ct);

                var allAssetIds = new List<Guid?>();
                allAssetIds.Add(school.LogoAssetId);
                allAssetIds.AddRange(studentsToReport.Select(s => s.PhotoAssetId));
                allAssetIds.Add(formTeacher?.SignatureFileId);
                allAssetIds.Add(headTeacher?.SignatureFileId);

                var assetUrls = await AssetUrlResolver.ResolveAsync(
                    _context, request.AccountId, allAssetIds, ct);

                string UrlOf(Guid? id) =>
                    id.HasValue && assetUrls.TryGetValue(id.Value, out var url) ? url : null;

                // ── Score breakdown per student (unchanged, still all subjects) ──
                var subjectBreakdownByStudent =
                    new Dictionary<Guid, Dictionary<AcademicSubjects, (decimal? Test, decimal? Exam, decimal? Total)>>();

                foreach (var student in allClassStudents)
                {
                    var map = new Dictionary<AcademicSubjects, (decimal? Test, decimal? Exam, decimal? Total)>();

                    var studentScores = scores
                        .Where(s => s.StudentId == student.Id)
                        .ToList();

                    var scoreBySubject = studentScores
                        .Where(s => subjectIdToAcademicSubject.ContainsKey(s.SubjectId))
                        .GroupBy(s => subjectIdToAcademicSubject[s.SubjectId])
                        .ToDictionary(
                            g => g.Key,
                            g =>
                            {
                                var assessments = g
                                    .SelectMany(x => x.AssessmentScores)
                                    .Where(a => a.Score.HasValue)
                                    .ToList();

                                var testScores = assessments
                                    .Where(a => a.SubjectAssessment.Type == AssessmentType.Test)
                                    .Select(a => a.Score!.Value)
                                    .ToList();

                                var examScores = assessments
                                    .Where(a => a.SubjectAssessment.Type == AssessmentType.Exam)
                                    .Select(a => a.Score!.Value)
                                    .ToList();

                                decimal? testTotal = testScores.Any() ? testScores.Sum() : null;
                                decimal? examTotal = examScores.Any() ? examScores.Sum() : null;

                                decimal? total = null;
                                if (testTotal.HasValue || examTotal.HasValue)
                                    total = (testTotal ?? 0) + (examTotal ?? 0);

                                return new
                                {
                                    TestScore = testTotal,
                                    ExamScore = examTotal,
                                    TotalScore = total
                                };
                            }
                        );

                    foreach (var subject in allSubjects)
                    {
                        if (scoreBySubject.TryGetValue(subject, out var sc))
                        {
                            map[subject] = (sc.TestScore, sc.ExamScore, sc.TotalScore);
                        }
                        else
                        {
                            map[subject] = (null, null, null);
                        }
                    }

                    subjectBreakdownByStudent[student.Id] = map;
                }

                // ── Resolve the offered subject set using the SAME rule
                //    as the broadsheet — general-exposure term = full menu. ──
                var offeredSubjectsByStudent = new Dictionary<Guid, HashSet<AcademicSubjects>>();

                foreach (var studentData in allClassStudents)
                {
                    var countedSubjects = ResolveSubjectsForStudent(
                        isSeniorClass: isSeniorClass,
                        streamsActive: streamsActive,
                        stream: studentData.SeniorClassStream,
                        religious: studentData.ReligiousSubject,
                        language: studentData.LanguageSubject,
                        coreSubjects: coreSubjects,
                        scienceSubjects: scienceSubjects,
                        artsSubjects: artsSubjects,
                        commercialSubjects: commercialSubjects,
                        allSubjects: allSubjects,
                        religiousSet: religiousSubjectSet,
                        languageSet: languageSubjectSet);

                    offeredSubjectsByStudent[studentData.Id] = countedSubjects;
                }

                // ── Totals per student ──────────────────────────────────────
                var classRankables = new List<ClassRankableStudent>();
                var studentTotalsById = new Dictionary<Guid, StudentTotals>();

                foreach (var student in allClassStudents)
                {
                    var offered = offeredSubjectsByStudent[student.Id];
                    var breakdown = subjectBreakdownByStudent[student.Id];

                    int totalSubjects = offered.Count;

                    var totalScore = breakdown
                        .Where(kv => offered.Contains(kv.Key) && kv.Value.Total.HasValue)
                        .Sum(kv => kv.Value.Total!.Value);

                    var totalObtainable = totalSubjects * 100m;

                    var average = totalSubjects == 0
                        ? 0m
                        : totalScore / totalSubjects;

                    var percentage = totalObtainable == 0
                        ? 0m
                        : (totalScore / totalObtainable) * 100m;

                    studentTotalsById[student.Id] = new StudentTotals
                    {
                        TotalScore = totalScore,
                        TotalObtainable = totalObtainable,
                        TotalSubjects = totalSubjects,
                        Average = Math.Round(average, 2),
                        Percentage = Math.Round(percentage, 2),
                    };

                    classRankables.Add(new ClassRankableStudent
                    {
                        StudentId = student.Id,
                        StudentName = $"{student.LastName} {student.FirstName}".Trim(),
                        Average = Math.Round(average, 2),
                        Stream = student.SeniorClassStream
                    });
                }

                // ── Positions: per-stream when streams active, class-wide otherwise ──
                if (streamsActive)
                {
                    var byStream = classRankables.GroupBy(r => r.Stream ?? StreamType.None);
                    foreach (var group in byStream)
                    {
                        _resultHelper.AssignClassPositions(group.ToList());
                    }
                }
                else
                {
                    _resultHelper.AssignClassPositions(classRankables);
                }

                var classPositionByStudent = classRankables
                    .Where(x => x.Position.HasValue && x.Position.Value > 0)
                    .ToDictionary(
                        x => x.StudentId,
                        x => $"{x.Position!.Value}{OrdinalSuffix(x.Position.Value)}");

                // ── Subject rankings (ranked only among students who take that subject) ──
                var subjectRankings = new Dictionary<AcademicSubjects, Dictionary<Guid, int>>();

                foreach (var subject in allSubjects)
                {
                    var totalsByStudent = allClassStudents
                        .Select(st =>
                        {
                            decimal? total = null;
                            if (subjectBreakdownByStudent[st.Id].TryGetValue(subject, out var b)
                                && b.Total.HasValue)
                            {
                                total = b.Total;
                            }

                            return new { StudentId = st.Id, Total = total };
                        })
                        .Where(x => x.Total.HasValue)
                        .ToList();

                    var positions = new Dictionary<Guid, int>();
                    int currentRank = 0;
                    decimal? lastTotal = null;

                    foreach (var entry in totalsByStudent.OrderByDescending(x => x.Total!.Value))
                    {
                        if (lastTotal == null || entry.Total!.Value != lastTotal.Value)
                        {
                            currentRank++;
                            lastTotal = entry.Total.Value;
                        }
                        positions[entry.StudentId] = currentRank;
                    }

                    subjectRankings[subject] = positions;
                }

                var reports = new List<TerminalReportPrintModel>();

                var boundaries = await _context.RemarkSystems
                    .AsNoTracking()
                    .Where(g => g.AccountId == request.AccountId && g.ClassId == request.ClassId)
                    .SelectMany(g => g.RemarkBoundaries
                        .Select(b => new
                        {
                            b.LowerBound,
                            b.UpperBound,
                            b.Descriptor
                        }))
                    .ToListAsync(ct);

                string ResolveDescriptor(decimal average)
                {
                    if (boundaries.Count == 0) return "";

                    var match = boundaries.FirstOrDefault(b =>
                        average >= b.LowerBound &&
                        average <= b.UpperBound);

                    return match?.Descriptor ?? "";
                }

                foreach (var student in studentsToReport)
                {
                    var breakdown = subjectBreakdownByStudent[student.Id];
                    var offered = offeredSubjectsByStudent[student.Id];
                    var skill = affectiveSkills.TryGetValue(student.Id, out var sk) ? sk : null;

                    var subjectRows = new List<TerminalReportSubjectDto>();

                    // Only render rows for subjects the student is actually taking.
                    var subjectsForReport = allSubjects
                        .Where(s => offered.Contains(s))
                        .ToList();

                    foreach (var subject in subjectsForReport)
                    {
                        decimal? testScore = null;
                        decimal? examScore = null;
                        decimal? total = null;

                        if (breakdown.TryGetValue(subject, out var b))
                        {
                            testScore = b.Test;
                            examScore = b.Exam;
                            total = b.Total;
                        }

                        string positionText = "";
                        if (total.HasValue
                            && subjectRankings.TryGetValue(subject, out var positionsForSubject)
                            && positionsForSubject.TryGetValue(student.Id, out var rank))
                        {
                            positionText = $"{rank}{OrdinalSuffix(rank)}";
                        }

                        string remark = "";
                        if (total.HasValue)
                        {
                            remark = total.Value switch
                            {
                                >= 80 => "Excellent",
                                >= 70 => "Very Good",
                                >= 60 => "Good",
                                >= 50 => "Fair / Credit",
                                >= 40 => "Pass",
                                _ => "Fail"
                            };
                        }

                        subjectRows.Add(new TerminalReportSubjectDto
                        {
                            SubjectName = subject.GetEnumDescription(),
                            ExamScore = examScore,
                            TestScore = testScore,
                            Total = total,
                            Position = positionText,
                            Remark = remark
                        });
                    }

                    if (!studentTotalsById.TryGetValue(student.Id, out var totals))
                    {
                        totals = new StudentTotals();
                    }

                    classPositionByStudent.TryGetValue(student.Id, out var classPositionText);

                    reports.Add(new TerminalReportPrintModel
                    {
                        SchoolLogoUrl = UrlOf(school.LogoAssetId),
                        SchoolName = school.SchoolName,
                        SchoolAddress = schoolAddressText ?? "",
                        SchoolEmail = school.SchoolEmail ?? "",
                        ClassPosition = classPositionText ?? "",

                        StudentPhotoUrl = UrlOf(student.PhotoAssetId),
                        StudentId = student.StudentUniqueId ?? "",
                        StudentName = $"{student.LastName} {student.FirstName}".Trim(),
                        ClassName = classInfo.ClassName,
                        NoOnRoll = 0,

                        Session = request.SchoolSession.GetEnumDescription(),
                        Term = request.SchoolTerm.GetEnumDescription(),

                        TotalScore = totals.TotalScore,
                        Average = totals.Average,
                        Percentage = totals.Percentage,
                        TotalSubjects = totals.TotalSubjects,
                        AverageDisplay = totals.Average.ToString("F2"),
                        PercentageDisplay = totals.Percentage.ToString("F2"),

                        Title = "TERMINAL PROGRESS REPORT",
                        NextTermBegins = FormatNextTermBegins(school.NextTermBegins),
                        PromotedTo = "",

                        AttendanceOutOf = totalSessions,
                        AttendancePresent = presentCountsByStudent.TryGetValue(student.Id, out var p) ? p : 0,

                        Conduct = skill?.Conduct.GetEnumDescriptionOrEmpty() ?? "",
                        Attitude = skill?.Attitude.GetEnumDescriptionOrEmpty() ?? "",
                        Interest = skill?.Interest.GetEnumDescriptionOrEmpty() ?? "",

                        ClassTeacherRemark = ResolveDescriptor(totals.Average),

                        Subjects = subjectRows,

                        ClassTeacherName = formTeacher == null
                            ? ""
                            : $"{formTeacher.FirstName} {formTeacher.LastName}",
                        ClassTeacherSignatureUrl = UrlOf(formTeacher?.SignatureFileId),

                        HeadTeacherName = headTeacher == null
                            ? ""
                            : $"{headTeacher.FirstName} {headTeacher.LastName}",
                        HeadTeacherSignatureUrl = UrlOf(headTeacher?.SignatureFileId),

                        ShowHeader = true,
                        ShowFooter = true,
                        ShowLegend = true,
                        Landscape = false,
                        IsPreview = false,

                        StudentIdAsGuid = student.Id,
                        SchoolIdAsGuid = school.Id
                    });
                }

                return new Result
                {
                    SchoolId = school.Id,
                    ClassId = request.ClassId,
                    ClassName = classInfo.ClassName,
                    StreamsAreActive = streamsActive,
                    Reports = reports.Select(r => new ReportModel
                    {
                        StudentId = r.StudentIdAsGuid,
                        Model = r
                    }).ToList()
                };
            }

            // ─────────────────────────────────────────────────────────────────
            // Shared subject resolver — identical to the broadsheet's helper.
            // Keep these two implementations byte-for-byte identical, or better,
            // extract to a shared static class (recommended).
            // ─────────────────────────────────────────────────────────────────
            private static HashSet<AcademicSubjects> ResolveSubjectsForStudent(
                bool isSeniorClass,
                bool streamsActive,
                StreamType? stream,
                ReligiousSubjects religious,
                LanguageSubjects language,
                List<AcademicSubjects> coreSubjects,
                List<AcademicSubjects> scienceSubjects,
                List<AcademicSubjects> artsSubjects,
                List<AcademicSubjects> commercialSubjects,
                List<AcademicSubjects> allSubjects,
                HashSet<AcademicSubjects> religiousSet,
                HashSet<AcademicSubjects> languageSet)
            {
                var chosenReligion = religious switch
                {
                    ReligiousSubjects.CRS => (AcademicSubjects?)AcademicSubjects.ChristianReligiousKnowledge,
                    ReligiousSubjects.IRS => (AcademicSubjects?)AcademicSubjects.IslamicReligiousKnowledge,
                    _ => null
                };

                var chosenLanguage = language switch
                {
                    LanguageSubjects.IGBO => (AcademicSubjects?)AcademicSubjects.IgboLanguage,
                    LanguageSubjects.HAUSA => (AcademicSubjects?)AcademicSubjects.HausaLanguage,
                    LanguageSubjects.YORUBA => (AcademicSubjects?)AcademicSubjects.YorubaLanguage,
                    _ => null
                };

                HashSet<AcademicSubjects> resolved;

                if (!isSeniorClass)
                {
                    // (1) Non-senior: every class subject + chosen religion/language
                    resolved = new HashSet<AcademicSubjects>(
                        allSubjects.Where(s => !religiousSet.Contains(s) && !languageSet.Contains(s)));

                    if (chosenReligion.HasValue && allSubjects.Contains(chosenReligion.Value))
                        resolved.Add(chosenReligion.Value);
                    if (chosenLanguage.HasValue && allSubjects.Contains(chosenLanguage.Value))
                        resolved.Add(chosenLanguage.Value);
                }
                else if (!streamsActive || stream == null)
                {
                    // (2) Senior, general exposure: core + ALL electives
                    resolved = new HashSet<AcademicSubjects>(coreSubjects);
                    resolved.UnionWith(scienceSubjects);
                    resolved.UnionWith(artsSubjects);
                    resolved.UnionWith(commercialSubjects);

                    resolved.RemoveWhere(s => religiousSet.Contains(s) && s != chosenReligion);
                    resolved.RemoveWhere(s => languageSet.Contains(s) && s != chosenLanguage);

                    if (chosenReligion.HasValue && allSubjects.Contains(chosenReligion.Value))
                        resolved.Add(chosenReligion.Value);
                    if (chosenLanguage.HasValue && allSubjects.Contains(chosenLanguage.Value))
                        resolved.Add(chosenLanguage.Value);
                }
                else
                {
                    // (3) Senior, streams active: core + student's stream electives
                    var streamElectives = stream switch
                    {
                        StreamType.Science => scienceSubjects,
                        StreamType.Arts => artsSubjects,
                        StreamType.Commercial => commercialSubjects,
                        _ => new List<AcademicSubjects>()
                    };

                    resolved = new HashSet<AcademicSubjects>(coreSubjects);
                    resolved.UnionWith(streamElectives);

                    resolved.RemoveWhere(s => religiousSet.Contains(s) && s != chosenReligion);
                    resolved.RemoveWhere(s => languageSet.Contains(s) && s != chosenLanguage);

                    if (chosenReligion.HasValue && allSubjects.Contains(chosenReligion.Value))
                        resolved.Add(chosenReligion.Value);
                    if (chosenLanguage.HasValue && allSubjects.Contains(chosenLanguage.Value))
                        resolved.Add(chosenLanguage.Value);
                }

                return resolved;
            }

            private class ClassRankableStudent : IClassRankable
            {
                public Guid StudentId { get; set; }
                public string StudentName { get; set; } = "";
                public decimal Average { get; set; }
                public int? Position { get; set; }
                public string PositionText { get; set; } = "";

                /// <summary>
                /// Used to bucket positions per-stream when streams are active.
                /// </summary>
                public StreamType? Stream { get; set; }
            }

            private class StudentTotals
            {
                public decimal TotalScore { get; set; }
                public decimal TotalObtainable { get; set; }
                public int TotalSubjects { get; set; }
                public decimal Average { get; set; }
                public decimal Percentage { get; set; }
            }
        }
    }
}