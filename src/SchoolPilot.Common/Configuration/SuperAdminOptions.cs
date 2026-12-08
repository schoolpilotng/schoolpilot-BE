namespace SchoolPilot.Common.Configuration
{
    public class SuperAdminOptions
    {
        public const string SectionName = "SuperAdmins";

        public List<SuperAdminCredential> Accounts { get; set; } = new();
    }

    public class SuperAdminCredential
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string Name { get; set; } = "";
        public Guid? Id { get; set; }
    }
}