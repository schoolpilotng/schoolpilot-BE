

namespace SchoolPilot.Mailing.print.Models
{
    public class SchoolUserWelcomeEmailModel
    {
        public string FirstName { get; set; } = default!;
        public string LastName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string SchoolName { get; set; } = default!;
        public string? TemporaryPassword { get; set; }
        public string LoginUrl { get; set; } = "https://app.schoolpilot.app/login";
        public string SupportEmail { get; set; } = "support@schoolpilot.app";
    }
}
