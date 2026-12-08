

using SchoolPilot.Mailing.Models;

namespace SchoolPilot.Mailing.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(Email request);
    }
}
