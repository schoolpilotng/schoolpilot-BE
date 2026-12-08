

namespace SchoolPilot.Engines.Identity.Models
{
    public class AcceptUserInviteResponse
    {
        public Guid SubjectId { get; set; }
        public string Password { get; set; }
        public string RequestedFor { get; set; }
    }
}
