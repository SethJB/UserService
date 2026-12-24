using Microsoft.AspNetCore.Mvc;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Queries;

[ApiController]
[Route("v1/support-tickets")]
public class SupportTicketQueryController(ISupportTicketService supportTicketService, IUserService userService) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTicket(Guid id)
    {
        var ticket = await supportTicketService.GetTicketAsync(id);
        return ticket is null || ticket.UserId != User.UserId() ? NotFound() : Ok(ticket);
    }

    [HttpGet("number/{ticketNumber:int}")]
    public async Task<IActionResult> GetTicketByNumber(int ticketNumber)
    {
        var ticket = await supportTicketService.GetTicketByNumberAsync(ticketNumber);
        return ticket is null || ticket.UserId != User.UserId() ? NotFound() : Ok(ticket);
    }

    [HttpGet("user/{email}")]
    public async Task<IActionResult> GetTicketsByEmail(string email)
    {
        var account = await userService.GetUserAsync(User.UserId());
        if (account is null || !string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        var tickets = await supportTicketService.GetTicketsByEmailAsync(account.Email!);
        return Ok(tickets.Where(t => t.UserId == account.Id));
    }
}
