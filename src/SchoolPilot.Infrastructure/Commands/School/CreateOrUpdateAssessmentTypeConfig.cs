

using JetBrains.Annotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.BasicResults;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities.Assessment;
using SchoolPilot.Data.Helpers;
using System.Net;

namespace SchoolPilot.Infrastructure.Commands.School
{
    public static class CreateOrUpdateAssessmentTypeConfig
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }

            public List<AssessmentTypeConfigDto> Configs { get; set; } = new();
        }

        public class AssessmentTypeConfigDto
        {
            public AssessmentType AssessmentType { get; set; }
            public int MaxScore { get; set; }
        }

        [UsedImplicitly]
        public class Result : BasicActionResult
        {
            public List<AssessmentTypeConfig> UpdatedConfigs { get; set; } = new();
            public string Message { get; set; }

            public Result(string errorMessage) : base(errorMessage) { Message = errorMessage; }
            public Result(HttpStatusCode status) : base(status) { Message = status.ToString(); }
            public Result(List<AssessmentTypeConfig> configs, string message)
            {
                UpdatedConfigs = configs;
                Message = message;
            }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _readWriteContext;

            public Handler(ReadWriteSchoolPilotContext readWriteContext)
            {
                _readWriteContext = readWriteContext;
            }

            public async Task<Result> Handle(Request request, CancellationToken cancellationToken)
            {
                var updated = new List<AssessmentTypeConfig>();

                foreach (var dto in request.Configs)
                {
                    var existingConfig = await _readWriteContext.AssessmentTypesConfigs
                        .FirstOrDefaultAsync(x => x.AccountId == request.AccountId &&
                                                  x.AssessmentType == dto.AssessmentType,
                            cancellationToken);

                    if (existingConfig != null)
                    {
                        existingConfig.MaxScore = dto.MaxScore;
                        updated.Add(existingConfig);
                    }
                    else
                    {
                        var newConfig = new AssessmentTypeConfig
                        {
                            Id = SequentialGuid.Create(),
                            AccountId = request.AccountId,
                            AssessmentType = dto.AssessmentType,
                            MaxScore = dto.MaxScore,
                        };
                        await _readWriteContext.AssessmentTypesConfigs.AddAsync(newConfig, cancellationToken);
                        updated.Add(newConfig);
                    }
                }

                await _readWriteContext.SaveChangesAsync(cancellationToken);
                Logger.Info($"Batch update/create for {updated.Count} assessment types");

                return new Result(updated, "Assessment types updated successfully");
            }
        }
    }
}
