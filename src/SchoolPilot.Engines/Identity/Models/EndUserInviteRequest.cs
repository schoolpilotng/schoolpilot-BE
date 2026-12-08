

namespace SchoolPilot.Engines.Identity.Models
{
    public class EndUserInviteRequest
    {
        public string Email { get; set; }

        public string RequestingOrganization { get; set; }

        public string RequestingIndividualEmail { get; set; }

        public string RequestingIndividualFullName { get; set; }

        public string RequestingProduct { get; set; }
    }
}
