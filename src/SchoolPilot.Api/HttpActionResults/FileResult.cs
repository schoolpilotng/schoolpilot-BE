using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Threading.Tasks;

namespace SchoolPilot.Api.HttpActionResults
{
    public class FileResult : IActionResult
    {
        private readonly byte[]? _content;
        private readonly Stream? _contentStream;
        private readonly string _contentType;
        private readonly string _fileName;
        private readonly string _disposition;

        public FileResult(byte[] content, string contentType, string fileName, bool isPreview)
        {
            _content = content;
            _contentType = contentType;
            _fileName = fileName.Replace(" ", "");
            _disposition = isPreview ? "inline" : "attachment";
        }

        public FileResult(Stream content, string contentType, string fileName, bool isPreview)
        {
            _contentStream = content;
            _contentType = contentType;   // ✅ fixed
            _fileName = fileName.Replace(" ", "");
            _disposition = isPreview ? "inline" : "attachment";
        }

        public async Task ExecuteResultAsync(ActionContext context)
        {
            var response = context.HttpContext.Response;
            response.ContentType = _contentType;
            response.Headers.Add("Content-Disposition", $"{_disposition}; filename={_fileName}");

            if (_content != null)
            {
                await response.Body.WriteAsync(_content);
            }
            else if (_contentStream != null)
            {
                await _contentStream.CopyToAsync(response.Body);
            }
        }
    }
}