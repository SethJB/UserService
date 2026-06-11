using UserService.Core.Models;

namespace UserService.Core.Interfaces;

public interface ISupportTicketRepository
{
    Task<SupportTicket?> GetByIdAsync(Guid id);
    Task<SupportTicket?> GetByTicketNumberAsync(int ticketNumber);
    Task<IEnumerable<SupportTicket>> GetByEmailAsync(string email);
    Task<SupportTicket> CreateAsync(SupportTicket ticket);
}
