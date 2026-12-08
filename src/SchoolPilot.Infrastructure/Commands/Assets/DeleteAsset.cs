

using MediatR;
using Newtonsoft.Json;
using NLog;
using SchoolPilot.Infrastructure.Helpers.SuperbaseHelper;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Infrastructure.Commands.Assets
{
    public static class DeleteAsset
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        public class Command : IRequest<bool>
        {
            [Required]
            public Guid FileId { get; set; }

            [JsonIgnore]
            public Guid AccountId { get; set; }
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly SupabaseStorageService _storageService;

            public Handler(SupabaseStorageService storageService)
            {
                _storageService = storageService;
            }

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                try
                {
                    await _storageService.DeleteFileAsync(request.FileId, request.AccountId);
                    return true;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to get asset");
                    return false;
                }
            }
        }
    }
}
