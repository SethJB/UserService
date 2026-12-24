using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;

namespace UserService.Core.Services;

public class SupportTicketService(ISupportTicketRepository repository, IEmailService emailService) : ISupportTicketService
{
    public async Task<SupportTicketResponseDto> CreateTicketAsync(CreateSupportTicketDto dto, UserResponseDto author)
    {
        var ticket = new SupportTicket
        {
            Id = Guid.NewGuid(),
            Subject = dto.Subject,
            Description = dto.Description,
            UserId = author.Id,
            UserEmail = author.Email ?? string.Empty,
            UserPhone = author.PhoneNumber,
            UserFirstName = author.FirstName,
            UserLastName = author.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var created = await repository.CreateAsync(ticket);
        var response = MapToResponse(created);

        await emailService.SendSupportTicketNotificationAsync(response);

        return response;
    }

    public async Task<SupportTicketResponseDto?> GetTicketAsync(Guid id)
    {
        var ticket = await repository.GetByIdAsync(id);
        return ticket is null ? null : MapToResponse(ticket);
    }

    public async Task<SupportTicketResponseDto?> GetTicketByNumberAsync(int ticketNumber)
    {
        var ticket = await repository.GetByTicketNumberAsync(ticketNumber);
        return ticket is null ? null : MapToResponse(ticket);
    }

    public async Task<IEnumerable<SupportTicketResponseDto>> GetTicketsByEmailAsync(string email)
    {
        var tickets = await repository.GetByEmailAsync(email);
        return tickets.Select(MapToResponse);
    }

    private static SupportTicketResponseDto MapToResponse(SupportTicket ticket) => new()
    {
        Id = ticket.Id,
        TicketNumber = ticket.TicketNumber,
        Subject = ticket.Subject,
        Description = ticket.Description,
        UserId = ticket.UserId,
        UserEmail = ticket.UserEmail,
        UserPhone = ticket.UserPhone,
        UserFirstName = ticket.UserFirstName,
        UserLastName = ticket.UserLastName,
        CreatedAt = ticket.CreatedAt
    };
}
