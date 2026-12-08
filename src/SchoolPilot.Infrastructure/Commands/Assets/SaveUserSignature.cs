using MediatR;
using Microsoft.EntityFrameworkCore;
using NLog;
using SchoolPilot.Business.Interfaces;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;

namespace SchoolPilot.Infrastructure.Commands.Assets
{
    public static class SaveUserSignature
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public class Request : IRequest<Result>
        {
            public Guid AccountId { get; set; }
            public Guid UserId { get; set; }

            public Guid SignatureFileId { get; set; }
        }

        public class Result
        {
            public Guid SignatureFileId { get; set; }
            public string SignatureUrl { get; set; }
            public int DeletedOldSignatures { get; set; }
            public string Message { get; set; }
        }

        public class Handler : IRequestHandler<Request, Result>
        {
            private readonly ReadWriteSchoolPilotContext _context;
            private readonly ISupabaseStorageService _storageService;

            public Handler(
                ReadWriteSchoolPilotContext context,
                ISupabaseStorageService storageService)
            {
                _context = context;
                _storageService = storageService;
            }

            public async Task<Result> Handle(Request request, CancellationToken ct)
            {
                if (request.SignatureFileId == Guid.Empty)
                    return new Result { Message = "SignatureFileId is required" };

                var newFile = await _context.StoredFilesMetadatas
                    .Where(f => f.Id == request.SignatureFileId &&
                                f.AccountId == request.AccountId &&
                                !f.IsDeprecated)
                    .Select(f => new { f.Id, f.PublicUrl })
                    .FirstOrDefaultAsync(ct);

                if (newFile == null)
                    return new Result { Message = "Signature file not found" };

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == request.UserId, ct);

                if (user == null)
                    return new Result { Message = "User not found" };

                var oldSignatureId = user.SignatureFileId;
                int deletedCount = 0;

                if (oldSignatureId.HasValue &&
                    oldSignatureId.Value != request.SignatureFileId)
                {
                    var oldFile = await _context.StoredFilesMetadatas
                        .FirstOrDefaultAsync(f =>
                            f.Id == oldSignatureId.Value &&
                            f.AccountId == request.AccountId,
                            ct);

                    if (oldFile != null)
                    {
                        try
                        {
                            await _storageService.DeleteFileAsync(
                                oldFile.Id,
                                request.AccountId);
                            deletedCount = 1;
                        }
                        catch (Exception ex)
                        {
                            Logger.Warn(ex,
                                $"Failed to delete old signature file {oldFile.Id} " +
                                $"from Supabase for user {request.UserId}. " +
                                $"Continuing with new signature save.");
                        }

                        _context.StoredFilesMetadatas.Remove(oldFile);
                    }
                    else
                    {
                        Logger.Warn(
                            $"User {request.UserId} referenced missing signature file " +
                            $"{oldSignatureId.Value}. Clearing pointer.");
                    }
                }

                user.SignatureFileId = newFile.Id;
                user.ModifiedOn = DateTime.UtcNow;

                await _context.SaveChangesAsync(ct);

                return new Result
                {
                    SignatureFileId = newFile.Id,
                    SignatureUrl = newFile.PublicUrl,
                    DeletedOldSignatures = deletedCount,
                    Message = deletedCount > 0
                        ? $"Signature saved. Previous signature removed."
                        : "Signature saved.",
                };
            }
        }
    }
}