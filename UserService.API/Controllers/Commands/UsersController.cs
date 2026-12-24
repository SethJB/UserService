using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Commands;

[ApiController]
[Route("v1/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    private readonly TokenIssuer _tokens;

    public UsersController(IUserService userService, TokenIssuer tokens)
    {
        _userService = userService;
        _tokens = tokens;
    }

    private void StartSession(Guid userId) =>
        Response.Cookies.Append(TokenIssuer.CookieName, _tokens.Create(userId), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/",
            MaxAge = TokenIssuer.Lifetime,
        });

    [HttpPost("signin")]
    [AllowAnonymous]
    public async Task<IActionResult> SignIn([FromBody] SignInDto dto)
    {
        try
        {
            var user = await _userService.SignInAsync(dto);
            StartSession(user.Id);
            return Ok(user);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "Invalid email, phone number or password." });
        }
    }

    [HttpPost("signout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(TokenIssuer.CookieName);
        return NoContent();
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateUser([FromBody] UserDto dto)
    {
        try
        {
            var user = await _userService.CreateUserAsync(dto);
            StartSession(user.Id);
            return CreatedAtAction("GetUser", "UsersQuery", new { id = user.Id }, user);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("me/tutorial")]
    public async Task<IActionResult> MarkTutorialSeen()
    {
        try
        {
            await _userService.MarkTutorialSeenAsync(User.UserId());
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UserDto dto)
    {
        if (id != User.UserId()) return Forbid();

        try
        {
            var user = await _userService.UpdateUserAsync(id, dto);
            return Ok(user);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}/password")]
    public async Task<IActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordDto dto)
    {
        if (id != User.UserId()) return Forbid();

        try
        {
            await _userService.ChangePasswordAsync(id, dto);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new { message = "Current password is incorrect." });
        }
    }
}
