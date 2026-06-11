using UserService.Core.DTOs;

namespace UserService.Core.Interfaces;

public interface IEmailService
{
    Task SendSupportTicketNotificationAsync(SupportTicketResponseDto ticket);
    Task SendLoginCodeAsync(string toEmail, string firstName, string code);
}
