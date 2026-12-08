

using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Extensions;
using SchoolPilot.Data.Context;
using SchoolPilot.Infrastructure.Helpers;
using SchoolPilot.Print.Interfaces;
using SchoolPilot.Print.Model;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetClassBroadsheetPrint
    {
        public class Query : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }

            public Guid ClassId { get; set; }
            public SchoolSessions SchoolSession { get; set; }
            public SchoolTerms SchoolTerm { get; set; }
        }

        public class Result
        {
            public byte[] Content { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _context;
            private readonly ISubjectHelper _subjectHelper;
            private readonly IPrintService _printService;
            private readonly IResultHelper _resultHelper;

            public Handler(
                ReadSchoolPilotContext context,
                ISubjectHelper subjectHelper,
                IPrintService printService,
                IResultHelper resultHelper)
            {
                _context = context;
                _subjectHelper = subjectHelper;
                _printService = printService;
                _resultHelper = resultHelper;
            }

            public async Task<Result> Handle(Query request, CancellationToken ct)
            {
                var schoolName = await _context.Schools
                    .Where(s => s.AccountId == request.AccountId)
                    .Select(s => s.SchoolName)
                    .FirstAsync(ct);

                var classInfo = await _context.Classes
                    .Where(c => c.Id == request.ClassId)
                    .Select(c => new { c.ClassName })
                    .FirstAsync(ct);

                var students = await _context.Students
                    .Where(s => s.AccountId == request.AccountId &&
                                s.ClassRoomId == request.ClassId &&
                                !s.IsDeprecated)
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .Select(s => new
                    {
                        s.Id,
                        Name = s.LastName + " " + s.FirstName
                    })
                    .ToListAsync(ct);

                if (!students.Any())
                    throw new Exception("No students found");

                var classSubjects = await _context.ClassSubjects
                    .Where(cs => cs.AccountId == request.AccountId &&
                                 cs.ClassRoomId == request.ClassId)
                    .ToListAsync(ct);

                var subjectLookup = classSubjects
                    .ToDictionary(cs => cs.Id, cs => cs.Subject);

                var allSubjects = classSubjects
                    .Select(cs => cs.Subject)
                    .Distinct()
                    .OrderBy(s => s.ToString())
                    .ToList();

                var scores = await _context.StudentScores
                    .Where(ss => ss.AccountId == request.AccountId &&
                                 ss.ClassId == request.ClassId &&
                                 ss.SchoolSession == request.SchoolSession &&
                                 ss.SchoolTerm == request.SchoolTerm)
                    .Include(ss => ss.AssessmentScores)
                    .ToListAsync(ct);

                var rows = new List<BroadsheetPrintStudentDto>();

                foreach (var student in students)
                {
                    var studentScores = scores
                        .Where(s => s.StudentId == student.Id)
                        .ToList();

                    var scoreBySubject = studentScores
                        .Where(s => subjectLookup.ContainsKey(s.SubjectId))
                        .GroupBy(s => _subjectHelper.GetCanonical(subjectLookup[s.SubjectId]))
                        .ToDictionary(
                            g => g.Key,
                            g =>
                            {
                                var vals = g.SelectMany(x => x.AssessmentScores)
                                            .Where(a => a.Score.HasValue)
                                            .Select(a => a.Score!.Value)
                                            .ToList();

                                return vals.Any() ? vals.Sum() : (decimal?)null;
                            });
                     
                    var subjectScores = allSubjects
                        .Select(sub =>
                            scoreBySubject.TryGetValue(sub, out var v) ? v : null
                        ).ToList();

                    var totalSubjects = allSubjects.Count;
                    var totalScore = subjectScores.Where(x => x.HasValue).Sum(x => x!.Value);
                    var totalObtainable = totalSubjects * 100;

                    var avg = totalSubjects == 0 ? 0 : totalScore / totalSubjects;
                    var pct = totalObtainable == 0 ? 0 : (totalScore / totalObtainable) * 100;

                    rows.Add(new BroadsheetPrintStudentDto
                    {
                        StudentName = student.Name,
                        SubjectScores = subjectScores,
                        TotalSubjects = totalSubjects,
                        TotalScore = totalScore,
                        TotalObtainable = totalObtainable,
                        Average = Math.Round(avg, 2),
                        Percentage = Math.Round(pct, 2),
                        ResultStatus = pct >= 40 ? "Pass" : "Fail"
                    });
                }

                _resultHelper.AssignClassPositions(rows);

                foreach (var row in rows)
                {
                    row.PositionText = FormatOrdinal(row.Position);
                }

                var ranked = rows
                    .OrderBy(r => r.StudentName)
                    .ToList();

                for (int i = 0; i < rows.Count; i++)
                {
                    rows[i].SerialNumber = i + 1;
                }

                var printModel = new BroadsheetPrintModel
                {
                    Title = $"Broadsheet for {classInfo.ClassName}",
                    SchoolName = schoolName,
                    ClassName = classInfo.ClassName,
                    Session = request.SchoolSession.GetEnumDescription(),
                    Term = request.SchoolTerm.GetEnumDescription(),
                    SubjectNames = allSubjects.Select(s => s.GetEnumDescription()).ToList(),
                    Students = ranked,
                    ShowHeader = true,
                    ShowFooter = true,
                    Landscape = true,
                };

                var pdfBytes = await _printService.GeneratePdfAsync("Broadsheet", printModel);

                return new Result { Content = pdfBytes };
            }

            private static string FormatOrdinal(int? position)
            {
                if (!position.HasValue || position.Value <= 0)
                    return "–";

                int n = position.Value;
                int lastTwo = n % 100;
                int lastOne = n % 10;

                if (lastTwo >= 11 && lastTwo <= 13)
                    return $"{n}th";

                return lastOne switch
                {
                    1 => $"{n}st",
                    2 => $"{n}nd",
                    3 => $"{n}rd",
                    _ => $"{n}th",
                };
            }
        }

    }
}
