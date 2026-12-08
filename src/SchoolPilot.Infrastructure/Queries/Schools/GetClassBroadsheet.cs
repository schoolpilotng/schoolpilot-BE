using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Entities.Students;
using SchoolPilot.Data.Helpers;
using SchoolPilot.Infrastructure.Helpers;
using System.Linq;
using System.Net;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetClassBroadsheet
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            [JsonIgnore]
            public Guid UserId { get; set; }

            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
        }

        public class Result : BasicActionResult
        {
            public List<AcademicSubjects> Subjects { get; set; } = new();
            public List<BroadsheetResultDto> Students { get; set; } = new();

            /// <summary>
            /// True when this broadsheet's term is at or past the school's
            /// stream-selection threshold (i.e. students are on their chosen streams).
            /// False means "general exposure" term — everyone is on the full menu.
            /// </summary>
            public bool StreamsAreActive { get; set; }

            public Result() : base(HttpStatusCode.OK) { }
            public Result(string error) : base(error) { }
        }

        public class BroadsheetResultDto : IClassRankable
        {
            public Guid StudentId { get; set; }
            public string StudentName { get; set; } = "";

            public List<SubjectScoreDto> Subjects { get; set; } = new();

            public int TotalSubjects { get; set; }
            public decimal TotalObtainable { get; set; }
            public decimal TotalScore { get; set; }
            public decimal Average { get; set; }
            public decimal Percentage { get; set; }

            public int? Position { get; set; }

            public string PositionText { get; set; } = "";
            public string ResultStatus { get; set; } = "";

            /// <summary>
            /// Whether this student's stream electives are active for this term.
            /// In a "general exposure" term this is false for everyone.
            /// </summary>
            public bool StreamIsActive { get; set; }

            /// <summary>
            /// The stream the student has selected (may be null if not chosen yet).
            /// This is shown for labeling; it doesn't affect totals when
            /// StreamIsActive is false.
            /// </summary>
            public StreamType? Stream { get; set; }
        }

        public class SubjectScoreDto
        {
            public AcademicSubjects Subject { get; set; }
            public decimal? TotalScore { get; set; }

            public decimal? TestScore { get; set; }

            public decimal? ExamScore { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;
            private readonly ISubjectHelper _subjectHelper;
            private readonly IResultHelper _resultHelper;

            public Handler(ReadSchoolPilotContext readContext, ISubjectHelper subjectHelper, IResultHelper resultHelper)
            {
                _readContext = readContext;
                _subjectHelper = subjectHelper;
                _resultHelper = resultHelper;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                // ── 1. Load class subjects ───────────────────────────────────────
                var classSubjectsList = await _readContext.ClassSubjects
                    .Where(cs => cs.AccountId == request.AccountId &&
                                 cs.ClassRoomId == request.ClassId)
                    .Select(cs => new
                    {
                        cs.Id,
                        cs.Subject,
                        cs.SubjectType,
                        cs.ApplicableStream
                    })
                    .ToListAsync(ct);

                if (!classSubjectsList.Any())
                    return new Result("No subjects found for this class.");

                var subjectIdToAcademicSubject = classSubjectsList
                    .ToDictionary(cs => cs.Id, cs => cs.Subject);

                var classRoom = await _readContext.Classes
                    .FirstOrDefaultAsync(c => c.Id == request.ClassId, ct);

                if (classRoom == null)
                    return new Result("Class not found.");

                var school = await _readContext.Schools
                    .FirstOrDefaultAsync(s => s.AccountId == request.AccountId && !s.IsDeprecated, ct);

                if (school == null)
                    return new Result("School not found.");

                var normalizedClassName = (classRoom.ClassName ?? string.Empty)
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

                // ── 2. Partition the class's subject menu ────────────────────────
                var coreSubjects = classSubjectsList
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Core)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var scienceSubjects = classSubjectsList
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Elective &&
                                 cs.ApplicableStream == StreamType.Science)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var artsSubjects = classSubjectsList
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Elective &&
                                 cs.ApplicableStream == StreamType.Arts)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var commercialSubjects = classSubjectsList
                    .Where(cs => cs.SubjectType == SubjectAssignmentType.Elective &&
                                 cs.ApplicableStream == StreamType.Commercial)
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .ToList();

                var allSubjects = classSubjectsList
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .OrderBy(s => s.ToString())
                    .ToList();

                // ── 3. Determine if streams are active for this term ────────────
                // This is the SCHOOL-LEVEL gate, identical for every student.
                // If false, every senior student is on the FULL menu (core + all electives).
                // If true, each student follows their own stream.
                bool streamsActive = isSeniorClass &&
                    _subjectHelper.CanStudentChooseStream(
                        school,
                        classRoom.ClassName,
                        request.SchoolTerm);

                // ── 4. Load students ─────────────────────────────────────────────
                var studentIdsInClass = await ClassRosterHelper.GetStudentIdsInClassAsync(
                    _readContext,
                    request.AccountId,
                    request.ClassId,
                    request.SchoolSession,
                    request.SchoolTerm,
                    ct);

                if (!studentIdsInClass.Any())
                    return new Result("No students found in this class for the given session/term.");

                var studentsData = await _readContext.Students
                    .Where(s => studentIdsInClass.Contains(s.Id) && !s.IsDeprecated)
                    .Select(s => new
                    {
                        s.Id,
                        s.LastName,
                        s.FirstName,
                        s.ReligiousSubject,
                        s.LanguageSubject,
                        s.SeniorClassStream
                    })
                    .ToListAsync(ct);

                if (!studentsData.Any())
                    return new Result("No students found in this class.");

                // ── 5. Load scores ───────────────────────────────────────────────
                var scores = await _readContext.StudentScores
                    .Where(ss => ss.AccountId == request.AccountId &&
                                 ss.ClassId == request.ClassId &&
                                 ss.SchoolSession == request.SchoolSession &&
                                 ss.SchoolTerm == request.SchoolTerm)
                    .Include(ss => ss.AssessmentScores)
                    .ThenInclude(a => a.SubjectAssessment)
                    .ToListAsync(ct);

                // ── 6. Per-student computation ───────────────────────────────────
                var results = new List<BroadsheetResultDto>();

                var religiousSet = new HashSet<AcademicSubjects>
                {
                    AcademicSubjects.ChristianReligiousKnowledge,
                    AcademicSubjects.IslamicReligiousKnowledge
                };

                var languageSet = new HashSet<AcademicSubjects>
                {
                    AcademicSubjects.IgboLanguage,
                    AcademicSubjects.HausaLanguage,
                    AcademicSubjects.YorubaLanguage
                };

                foreach (var studentData in studentsData)
                {
                    var studentScores = scores
                        .Where(s => s.StudentId == studentData.Id)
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

                    // ⬇ Resolve the effective subject set for THIS student at THIS term.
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
                        religiousSet: religiousSet,
                        languageSet: languageSet);

                    // Display grid — always show every class subject as a column.
                    var subjectTotals = allSubjects
                        .Select(subject =>
                        {
                            if (scoreBySubject.TryGetValue(subject, out var score))
                                return new SubjectScoreDto
                                {
                                    Subject = subject,
                                    TestScore = score.TestScore,
                                    ExamScore = score.ExamScore,
                                    TotalScore = score.TotalScore
                                };

                            return new SubjectScoreDto
                            {
                                Subject = subject,
                                TestScore = null,
                                ExamScore = null,
                                TotalScore = null
                            };
                        })
                        .ToList();

                    // Totals — only from the resolved set.
                    var totalSubjects = countedSubjects.Count;

                    var totalScore = countedSubjects
                        .Select(s => scoreBySubject.TryGetValue(s, out var v) ? v.TotalScore : (decimal?)null)
                        .Where(v => v.HasValue)
                        .Sum(v => v!.Value);

                    var totalObtainable = totalSubjects * 100;

                    var average = totalSubjects == 0 ? 0 : totalScore / totalSubjects;
                    var percentage = totalObtainable == 0 ? 0 : (totalScore / totalObtainable) * 100;

                    results.Add(new BroadsheetResultDto
                    {
                        StudentId = studentData.Id,
                        StudentName = $"{studentData.LastName} {studentData.FirstName}",
                        Subjects = subjectTotals,
                        TotalSubjects = totalSubjects,
                        TotalScore = totalScore,
                        TotalObtainable = totalObtainable,
                        Average = Math.Round(average, 2),
                        Percentage = Math.Round(percentage, 2),
                        ResultStatus = percentage >= 40 ? "Pass" : "Fail",
                        StreamIsActive = streamsActive,
                        Stream = studentData.SeniorClassStream
                    });
                }

                // ── 7. Positions ─────────────────────────────────────────────────
                if (streamsActive)
                {
                    // When streams are active, positions should be computed
                    // WITHIN each stream (Science students ranked against Science,
                    // Arts against Arts) because their subject sets differ.
                    var byStream = results.GroupBy(r => r.Stream ?? StreamType.None);
                    foreach (var group in byStream)
                    {
                        _resultHelper.AssignClassPositions(group.ToList());
                    }
                }
                else
                {
                    // General exposure term — everyone takes the full menu,
                    // so class positions are comparable across the whole class.
                    _resultHelper.AssignClassPositions(results);
                }

                var ranked = results
                    .OrderBy(r => r.StudentName)
                    .ToList();

                return new Result
                {
                    Subjects = allSubjects,
                    Students = ranked,
                    StreamsAreActive = streamsActive
                };
            }

            // ─────────────────────────────────────────────────────────────────
            // Subject resolution
            //
            // Cases:
            //   (1) Non-senior                 → core + chosen religion/language
            //   (2) Senior, streams NOT active → core + ALL electives + chosen rel/lang
            //   (3) Senior, streams active     → core + student's stream electives + chosen rel/lang
            //
            // In every case, the chosen religion/language is kept; the
            // unchosen ones are dropped if they appear in the class's subject menu.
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

                    // Drop non-chosen religion/language, keep the chosen ones.
                    resolved.RemoveWhere(s => religiousSet.Contains(s) && s != chosenReligion);
                    resolved.RemoveWhere(s => languageSet.Contains(s) && s != chosenLanguage);

                    // Ensure chosen religion/language is present if offered.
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
        }
    }
}