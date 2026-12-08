

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.Assets;
using StackExchange.Redis.Extensions.Core.Abstractions;

namespace SchoolPilot.Api.Controllers
{
    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/assets")]
    public class AssetController : BaseApiController
    {
        private readonly IMediator _mediator;

        public AssetController(IMediator mediator, IRedisClient redisCache) : base(mediator, redisCache)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Upload a file and get back an AssetId for later use
        /// </summary>
        [HttpPost("upload")]
        [RequestSizeLimit(10_485_760)] // 10MB limit
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { message = "No file uploaded" });
                }

                // Validate file type
                var allowedTypes = new[] { "image/jpeg", "image/png", "image/jpg", "image/webp" };
                if (!allowedTypes.Contains(file.ContentType))
                {
                    return BadRequest(new { message = "Invalid file type. Only images are allowed." });
                }

                // Validate file size (5MB for images)
                if (file.Length > 5 * 1024 * 1024)
                {
                    return BadRequest(new { message = "File size too large. Maximum size is 5MB." });
                }

                using var stream = file.OpenReadStream();

                var command = new UploadAsset.Command
                {
                    AccountId = AccountId.GetValueOrDefault(),
                    FileName = file.FileName,
                    FileStream = stream,
                    ContentType = file.ContentType
                };

                var result = await _mediator.Send(command);

                if (result == null || result.FileId == Guid.Empty)
                {
                    return StatusCode(500, new { message = "File upload failed" });
                }

                return Ok(new
                {
                    fileId = result.FileId,
                    url = result.Url,
                    fileName = file.FileName,
                    contentType = file.ContentType
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Upload failed: {ex.Message}" });
            }
        }

        /// <summary>
        /// Get file by AssetId
        /// </summary>
        [HttpGet("{fileId}")]
        public async Task<IActionResult> GetFile(Guid fileId)
        {
            try
            {
                var query = new GetAsset.Query
                {
                    FileId = fileId,
                    AccountId = AccountId.GetValueOrDefault()
                };

                var result = await _mediator.Send(query);

                if (result == null)
                {
                    return NotFound();
                }

                return File(result.FileStream, result.ContentType, result.FileName);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        /// <summary>
        /// Delete file by AssetId
        /// </summary>
        [HttpDelete("{fileId}")]
        public async Task<IActionResult> DeleteFile(Guid fileId)
        {
            try
            {
                var command = new DeleteAsset.Command
                {
                    FileId = fileId,
                    AccountId = AccountId.GetValueOrDefault()
                };

                var result = await _mediator.Send(command);

                if (!result)
                {
                    return NotFound();
                }

                return Ok(new { message = "File deleted successfully" });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
