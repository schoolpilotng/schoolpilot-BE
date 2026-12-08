

namespace SchoolPilot.Mailing.print.Models
{
    public class DemoRequestEmailModel
    {
        public string SchoolName { get; set; } = default!;
        public string ContactName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string Phone { get; set; } = "";
        public string SchoolCategoryName { get; set; } = default!;
        public string SchoolSize { get; set; } = default!;
        public string PreferredTime { get; set; } = "";
        public string Message { get; set; } = "";
        public string SubmittedAt { get; set; } = default!;
    }
}
