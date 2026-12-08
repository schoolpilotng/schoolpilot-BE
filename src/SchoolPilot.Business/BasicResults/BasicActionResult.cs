using System.Net;

namespace SchoolPilot.Business.BasicResults
{
    public class BasicActionResult : IActionResult
    {
        public HttpStatusCode Status { get; set; }

        public string Message { get; set; }

        public BasicActionResult(string errorMessage)
        {
            Message = errorMessage;
            Status = HttpStatusCode.BadRequest;
        }

        public BasicActionResult()
        {
            Status = HttpStatusCode.OK;
        }

        public BasicActionResult(HttpStatusCode status)
        {
            Status = status;
        }
    }
}
