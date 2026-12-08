

namespace SchoolPilot.Mailing.Models
{
    public class OtpCodeModel
    {
        public string Code { get; set; } = default!;

        public int ExpiryMinutes { get; set; } = 10;

        public string Purpose { get; set; } = default!;

        public string? UserName { get; set; }

        public string SupportEmail { get; set; } = "support@schoolpilot.app";
    }
}
