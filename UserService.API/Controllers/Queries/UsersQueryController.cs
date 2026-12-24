using Microsoft.AspNetCore.Mvc;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Queries;

[ApiController]
[Route("v1/users")]
public class UsersQueryController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersQueryController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await _userService.GetUserAsync(User.UserId());
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUser(Guid id)
    {
        if (id != User.UserId()) return Forbid();

        var user = await _userService.GetUserAsync(id);
        return user is null ? NotFound() : Ok(user);
    }
}
