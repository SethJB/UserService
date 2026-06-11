using Microsoft.AspNetCore.Mvc;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Queries;

[ApiController]
[Route("v1/support-tickets")]
public class SupportTicketQueryController(ISupportTicketService supportTicketService) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTicket(Guid id)
    {
        var ticket = await supportTicketService.GetTicketAsync(id);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpGet("number/{ticketNumber:int}")]
    public async Task<IActionResult> GetTicketByNumber(int ticketNumber)
    {
        var ticket = await supportTicketService.GetTicketByNumberAsync(ticketNumber);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpGet("user/{email}")]
    public async Task<IActionResult> GetTicketsByEmail(string email)
    {
        var tickets = await supportTicketService.GetTicketsByEmailAsync(email);
        return Ok(tickets);
    }
}
