using UserService.Core.DTOs;

namespace UserService.Core.Interfaces;

public interface ISupportTicketService
{
    Task<SupportTicketResponseDto> CreateTicketAsync(CreateSupportTicketDto dto);
    Task<SupportTicketResponseDto?> GetTicketAsync(Guid id);
    Task<SupportTicketResponseDto?> GetTicketByNumberAsync(int ticketNumber);
    Task<IEnumerable<SupportTicketResponseDto>> GetTicketsByEmailAsync(string email);
}
