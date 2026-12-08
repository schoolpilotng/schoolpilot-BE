

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;

namespace SchoolPilot.Infrastructure.Queries.Schools
{
    public static class GetAssessmentTypeConfigs
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public List<AssessmentTypeConfigDto> Configs { get; set; }

            public Result(string errorMessage) : base(errorMessage) { }

            public Result(List<AssessmentTypeConfigDto> configs)
            {
                Configs = configs;
            }
        }

        public class AssessmentTypeConfigDto
        {
            public Guid Id { get; set; }
            public AssessmentType AssessmentType { get; set; }
            public int MaxScore { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadSchoolPilotContext _readContext;

            public Handler(ReadSchoolPilotContext readContext)
            {
                _readContext = readContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                try
                {
                    var configs = await _readContext.AssessmentTypesConfigs
                        .Where(x => x.AccountId == request.AccountId)
                        .Select(x => new AssessmentTypeConfigDto
                        {
                            Id = x.Id,
                            AssessmentType = x.AssessmentType,
                            MaxScore = x.MaxScore
                        })
                        .ToListAsync(cancellationToken);

                    return new Result(configs);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Error fetching AssessmentTypeConfigs");
                    return new Result("Failed to fetch AssessmentTypeConfigs");
                }
            }
        }

    }
}
