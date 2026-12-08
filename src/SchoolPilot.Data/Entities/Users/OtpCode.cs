

using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Users
{
    public class OtpCode : IEntity, IAuditable
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }
        public string CodeHash { get; set; }
        public OtpPurpose Purpose { get; set; }
        public DateTime ExpiryTime { get; set; }
        public bool IsUsed { get; set; }
        public int AttemptCount { get; set; }
        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }
        public string? RequestedFromIp { get; set; }
    }

    public enum OtpPurpose
    {
        PasswordReset = 1,
        EmailVerification = 2
    }
}
