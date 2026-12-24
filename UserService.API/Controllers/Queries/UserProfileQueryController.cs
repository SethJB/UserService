using Microsoft.AspNetCore.Mvc;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Queries;

[ApiController]
[Route("v1/userprofile")]
public class UserProfileQueryController : ControllerBase
{
    private readonly IUserProfileService _userProfileService;

    public UserProfileQueryController(IUserProfileService userProfileService)
    {
        _userProfileService = userProfileService;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMine() => Ok(await _userProfileService.GetMineAsync(User.UserId()));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUserProfile(Guid id)
    {
        var userProfile = await _userProfileService.GetUserProfileAsync(id);
        return userProfile is null || userProfile.UserId != User.UserId() ? NotFound() : Ok(userProfile);
    }

    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetUserProfileByUserId(Guid userId)
    {
        if (userId != User.UserId()) return Forbid();

        var userProfile = await _userProfileService.GetUserProfileByUserIdAsync(userId);
        return userProfile is null ? NotFound() : Ok(userProfile);
    }
}
