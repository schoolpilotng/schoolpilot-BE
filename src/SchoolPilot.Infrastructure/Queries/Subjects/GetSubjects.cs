using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Subjects
{
    public static class GetSubjects
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            public Guid AccountId { get; set; }
            public SchoolLevel Level { get; set; }
            public int Page { get; set; }
            public int PageLength { get; set; }
        }

        public class Result : PagedResult<ClassSubjectsDto>
        {
        }

        public class ClassSubjectsDto
        {
            public Guid ClassId { get; set; }
            public string ClassName { get; set; }
            public List<ClassSubjectRow> Subjects { get; set; } = new();
        }

        /// <summary>
        /// One row per subject assigned to the class.
        /// `Stream` is null for core subjects (every student takes them) and
        /// set for senior-class electives (Science / Arts / Commercial).
        /// </summary>
        public class ClassSubjectRow
        {
            public AcademicSubjects SubjectId { get; set; }
            public StreamType? Stream { get; set; }
            public SubjectAssignmentType SubjectType { get; set; }
        }

        [UsedImplicitly]
        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;
            private readonly IMapper _mapper;

            public Handler(ReadSchoolPilotContext readContext, IMapper mapper)
            {
                _readContext = readContext;
                _mapper = mapper;
            }

            public async Task<Result> Handle(Query message, CancellationToken cancellationToken)
            {
                var schoolId = await _readContext.Schools
                    .Where(x => x.AccountId == message.AccountId)
                    .Select(x => x.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                var query =
                    from c in _readContext.Classes
                    where c.AccountId == message.AccountId
                          && c.SchoolId == schoolId
                          && !c.IsDeprecated
                    select new ClassSubjectsDto
                    {
                        ClassId = c.Id,
                        ClassName = c.ClassName,
                        Subjects = _readContext.ClassSubjects
                            .Where(cs =>
                                cs.ClassRoomId == c.Id &&
                                cs.AccountId == message.AccountId)
                            .Select(cs => new ClassSubjectRow
                            {
                                SubjectId = cs.Subject,
                                Stream = cs.ApplicableStream,
                                SubjectType = cs.SubjectType
                            })
                            .ToList()
                    };

                var pagedResult = await query
                    .OrderBy(x => x.ClassName)
                    .ToPageResultsAsync(message);

                if (!pagedResult.Items.Any())
                {
                    return new Result
                    {
                        Items = pagedResult.Items,
                        ItemCount = pagedResult.ItemCount,
                        PageLength = pagedResult.PageLength,
                        CurrentPage = pagedResult.CurrentPage,
                        PageCount = pagedResult.PageCount
                    };
                }

                return _mapper.Map<Result>(pagedResult);
            }
        }
    }
}