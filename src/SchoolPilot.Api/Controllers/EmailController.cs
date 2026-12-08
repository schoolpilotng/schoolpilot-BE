
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Mailing.Interfaces;
using SchoolPilot.Mailing.Models;

namespace SchoolPilot.Api.Controllers
{

    [ApiVersion((int)ApiVersions.v1)]
    [Route("api/{version}/emails")]
    [ApiController]
    public class EmailController : ControllerBase
    {
        private readonly IEmailService _emailService;

        public EmailController(IEmailService emailService)
        {
            _emailService = emailService;
        }

        [HttpPost]
        public IActionResult SendEmail([FromForm] Email request)
        {
            _emailService.SendEmailAsync(request);

            return Ok();
        }

        [HttpPost("welcome")]
        public async Task<IActionResult> SendWelcomeEmail([FromBody] WelcomeEmailModel request)
        {
            foreach (var recipient in request.Recipients)
            {

                var emailRequest = new Email
                {
                    To = new List<string> { recipient.Email },
                    Cc = new List<string> { "manager@schoolpilot.com" }, // CC recipients
                    Bcc = new List<string> { "archive@schoolpilot.com" }, // BCC recipients
                    Subject = "Welcome to School Pilot!",
                    TemplateName = "WelcomeEmail",
                    Model = new WelcomeEmailModel
                    {
                        Recipients = new List<Recipient> { recipient },
                        LoginUrl = request.LoginUrl,
                        SupportEmail = "support@schoolpilot.com"
                    }
                };

                await _emailService.SendEmailAsync(emailRequest);
            }

            return Ok();
        }
    }
}
