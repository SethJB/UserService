using Microsoft.AspNetCore.Mvc;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Commands;

[ApiController]
[Route("v1/support-tickets")]
public class SupportTicketController(ISupportTicketService supportTicketService, IUserService userService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTicket([FromBody] CreateSupportTicketDto dto)
    {
        var author = await userService.GetUserAsync(User.UserId());
        if (author is null) return Unauthorized();

        var ticket = await supportTicketService.CreateTicketAsync(dto, author);
        return CreatedAtAction("GetTicket", "SupportTicketQuery", new { id = ticket.Id }, ticket);
    }
}
