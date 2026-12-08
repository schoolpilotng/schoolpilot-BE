using Microsoft.EntityFrameworkCore;
using SchoolPilot.Business.Interfaces;
using SchoolPilot.Business.Model;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Data.Helpers;
using Supabase;

namespace SchoolPilot.Infrastructure.Helpers.SuperbaseHelper
{
    public class SupabaseStorageService : ISupabaseStorageService
    {
        private readonly Client _supabase;
        private const string BucketName = "schoolpilot_bucket";
        private readonly ReadWriteSchoolPilotContext _readWriteContext;

        public SupabaseStorageService(Client supabase, ReadWriteSchoolPilotContext context)
        {
            _supabase = supabase;
            _readWriteContext = context;
        }

        public async Task<FileUploadResult> UploadFileAsync(FileUploadRequest request)
        {
            try
            {
                var storage = _supabase.Storage.From(BucketName);

                var fileId = SequentialGuid.Create();
                var uniqueFileName = $"{request.AccountId}/{fileId}_{Path.GetFileName(request.FileName)}";

                using var memoryStream = new MemoryStream();
                await request.FileStream.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();

                Console.WriteLine("Uploading file to Supabase...");
                Console.WriteLine($"Bucket: {BucketName}");
                Console.WriteLine($"Path: {uniqueFileName}");
                Console.WriteLine($"Size: {fileBytes.Length} bytes");
                Console.WriteLine($"ContentType: {request.ContentType}");

                var result = await storage.Upload(
                    fileBytes,
                    uniqueFileName,
                    new Supabase.Storage.FileOptions
                    {
                        ContentType = request.ContentType,
                        Upsert = false
                    });

                Console.WriteLine("Upload successful!");
                Console.WriteLine($"Result: {result}");

                var publicUrl = storage.GetPublicUrl(uniqueFileName);

                var metadata = new StoredFilesMetadata
                {
                    Id = fileId,
                    AccountId = request.AccountId,
                    FileName = request.FileName,
                    ContentType = request.ContentType,
                    FileSize = fileBytes.Length,
                    StoragePath = uniqueFileName,
                    PublicUrl = publicUrl
                };

                await _readWriteContext.StoredFilesMetadatas.AddAsync(metadata);
                await _readWriteContext.SaveChangesAsync();

                return new FileUploadResult
                {
                    FileId = fileId,
                    PublicUrl = publicUrl
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ SUPABASE UPLOAD FAILED");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }

                throw;          
            }
        }

        public async Task<FileDownloadResult> DownloadFileAsync(Guid fileId, Guid accountId)
        {
            var metadata = await _readWriteContext.StoredFilesMetadatas
                .Where(x => x.Id == fileId && x.AccountId == accountId).FirstOrDefaultAsync();

            if(metadata == null)
            {
                throw new UnauthorizedAccessException("File not found or access denied");
            }
            var storage = _supabase.Storage.From(BucketName);
            var bytes = await storage.DownloadPublicFile(metadata.StoragePath);

            return new FileDownloadResult
            {
                FileStream = new MemoryStream(bytes),
                FileName = metadata.FileName,
                ContentType = metadata.ContentType
            };
        }

        public async Task<string> GetFileUrlAsync(Guid fileId, Guid accountId)
        {
            var metadata = await _readWriteContext.StoredFilesMetadatas
                .Where(x => x.Id == fileId && x.AccountId == accountId).FirstOrDefaultAsync();

            if (metadata == null)
            {
                throw new UnauthorizedAccessException("File not found or access denied");
            }

            return metadata.PublicUrl;
        }

        public async Task DeleteFileAsync(Guid fileId, Guid accountId)
        {
            var metadata = await _readWriteContext.StoredFilesMetadatas
                .Where(x => x.Id == fileId && x.AccountId == accountId).FirstOrDefaultAsync();

            if (metadata == null)
            {
                throw new UnauthorizedAccessException("File not found or access denied");
            }

            var storage = _supabase.Storage.From(BucketName);
            await storage.Remove(metadata.StoragePath);

            metadata.IsDeprecated = true;
            await _readWriteContext.SaveChangesAsync();
        }

    }
}