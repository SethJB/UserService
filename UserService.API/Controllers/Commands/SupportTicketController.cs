using Microsoft.AspNetCore.Mvc;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Commands;

[ApiController]
[Route("v1/support-tickets")]
public class SupportTicketController(ISupportTicketService supportTicketService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTicket([FromBody] CreateSupportTicketDto dto)
    {
        var ticket = await supportTicketService.CreateTicketAsync(dto);
        return CreatedAtAction("GetTicket", "SupportTicketQuery", new { id = ticket.Id }, ticket);
    }
}
