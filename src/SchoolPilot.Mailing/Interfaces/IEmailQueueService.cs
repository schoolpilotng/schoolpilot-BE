

using SchoolPilot.Mailing.Models;

namespace SchoolPilot.Mailing.Interfaces
{
    public interface IEmailQueueService
    {
        Task QueueEmailAsync(Email email);
    }
}
