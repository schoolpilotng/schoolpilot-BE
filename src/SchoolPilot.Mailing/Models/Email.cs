

using Microsoft.AspNetCore.Http;

namespace SchoolPilot.Mailing.Models
{
    public class Email
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public List<string> To { get; set; } = new List<string>();
        public List<string> Cc { get; set; } = new List<string>();
        public List<string> Bcc { get; set; } = new List<string>();

        public string From { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        public IFormFile Attachment { get; set; }

        public string TemplateName { get; set; }
        public object Model { get; set; }
    }

    // WelcomeEmailModel.cs
    public class WelcomeEmailModel
    {
        public List<Recipient> Recipients { get; set; } = new List<Recipient>();
        public string LoginUrl { get; set; }
        public string SupportEmail { get; set; }
    }

    public class Recipient
    {
        public string Email { get; set; }
        public string Name { get; set; }
    }

    // OtpEmailModel.cs
    //public class OtpEmailModel
    //{
    //    public string Name { get; set; }
    //    public string OtpCode { get; set; }
    //    public int ExpiryMinutes { get; set; }
    //}

    // In SchoolPilot.Mailing.Models namespace
    //public class SchoolUserWelcomeEmailModel
    //{
    //    public string FirstName { get; set; }
    //    public string LastName { get; set; }
    //    public string Email { get; set; }
    //    public string SchoolName { get; set; }
    //    public string LoginUrl { get; set; } = "https://app.schoolpilot.com/login";
    //    public string SupportEmail { get; set; } = "support@schoolpilot.com";
    //    public string TemporaryPassword { get; set; }
    //}
}
