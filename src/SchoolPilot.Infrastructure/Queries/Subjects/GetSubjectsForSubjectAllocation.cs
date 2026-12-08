

using AutoMapper;
using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Common.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Helpers;

namespace SchoolPilot.Infrastructure.Queries.Subjects
{
    public static class GetSubjectsForSubjectAllocation
    {
        public class Query : IRequest<Result>, IPagedRequest
        {
            public Guid AccountId { get; set; }
            public SchoolLevel Level { get; set; }

            public int Page { get; set; }
            public int PageLength { get; set; }
        }

        public class Result : PagedResult<SubjectModel>
        {
        }

        public class SubjectModel
        {
            public Guid Id { get; set; }
            public AcademicSubjects Subject { get; set; }
            public List<ClassModel> Classes { get; set; } = new();
        }

        public class ClassModel
        {
            public Guid Id { get; set; }
            public string ClassName { get; set; }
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

                var query = _readContext.Subjects
                    .Where(s =>
                        s.AccountId == message.AccountId &&
                        s.SchoolId == schoolId
                    )
                    .Select(s => new SubjectModel
                    {
                        Id = s.Id,
                        Subject = s.Subject,

                        Classes = s.ClassRooms
                            .Where(c =>
                                !_readContext.SubjectClassTeachers.Any(sct =>
                                    sct.SubjectId == s.Id &&
                                    sct.ClassId == c.Id &&
                                    sct.AccountId == message.AccountId
                                )
                            )
                            .Select(c => new ClassModel
                            {
                                Id = c.Id,
                                ClassName = c.ClassName
                            })
                            .ToList()
                    })
                    .Where(s => s.Classes.Any());

                var result = await query.ToPageResultsAsync(message);

                if (!result.Items.Any())
                    return new Result { Items = result.Items };

                return _mapper.Map<Result>(result);
            }
        }
    }
}
