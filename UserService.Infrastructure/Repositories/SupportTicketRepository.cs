using Microsoft.EntityFrameworkCore;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Infrastructure.Data;

namespace UserService.Infrastructure.Repositories;

public class SupportTicketRepository(AppDbContext context) : ISupportTicketRepository
{
    public Task<SupportTicket?> GetByIdAsync(Guid id) =>
        context.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);

    public Task<SupportTicket?> GetByTicketNumberAsync(int ticketNumber) =>
        context.SupportTickets.FirstOrDefaultAsync(t => t.TicketNumber == ticketNumber);

    public async Task<IEnumerable<SupportTicket>> GetByEmailAsync(string email) =>
        await context.SupportTickets
            .Where(t => t.UserEmail == email)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

    public async Task<SupportTicket> CreateAsync(SupportTicket ticket)
    {
        context.SupportTickets.Add(ticket);
        await context.SaveChangesAsync();
        return ticket;
    }
}
