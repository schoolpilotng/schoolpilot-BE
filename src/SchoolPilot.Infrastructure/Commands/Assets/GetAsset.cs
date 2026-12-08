

using MediatR;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Infrastructure.Helpers.SuperbaseHelper;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Infrastructure.Commands.Assets
{
    public static class GetAsset
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        public class Query : IRequest<Result>
        {
            [Required]
            public Guid FileId { get; set; }

            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        public class Result
        {
            public Stream FileStream { get; set; }
            public string FileName { get; set; }
            public string ContentType { get; set; }
        }

        public class Handler : IRequestHandler<Query, Result>
        {
            private readonly SupabaseStorageService _storageService;

            public Handler(SupabaseStorageService storageService)
            {
                _storageService = storageService;
            }

            public async Task<Result> Handle(Query request, CancellationToken cancellationToken)
            {
                try
                {
                    var downloadResult = await _storageService.DownloadFileAsync(request.FileId, request.AccountId);

                    return new Result
                    {
                        FileStream = downloadResult.FileStream,
                        FileName = downloadResult.FileName,
                        ContentType = downloadResult.ContentType
                    };
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to get asset");
                    throw;
                }
            }
        }
    }
}
