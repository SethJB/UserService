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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUser(Guid id)
    {
        var user = await _userService.GetUserAsync(id);
        return user is null ? NotFound() : Ok(user);
    }
}
