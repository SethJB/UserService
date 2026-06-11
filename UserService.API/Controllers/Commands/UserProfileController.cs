using Microsoft.AspNetCore.Mvc;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.API.Controllers.Commands;

[ApiController]
[Route("v1/userprofile")]
public class UserProfileController : ControllerBase
{
    private readonly IUserProfileService _userProfileService;
    private readonly IWebHostEnvironment _env;

    public UserProfileController(IUserProfileService userProfileService, IWebHostEnvironment env)
    {
        _userProfileService = userProfileService;
        _env = env;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateUserProfile([FromForm] UserProfileDto dto, IFormFile? avatar)
    {
        try
        {
            var avatarPath = await SaveAvatarAsync(avatar);
            var userProfile = await _userProfileService.CreateUserProfileAsync(dto, avatarPath);
            return CreatedAtAction("GetUserProfile", "UserProfileQuery", new { id = userProfile.Id }, userProfile);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateUserProfile(Guid id, [FromForm] UserProfileDto dto, IFormFile? avatar)
    {
        try
        {
            var avatarPath = await SaveAvatarAsync(avatar);
            var userProfile = await _userProfileService.UpdateUserProfileAsync(id, dto, avatarPath);
            return Ok(userProfile);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private async Task<string?> SaveAvatarAsync(IFormFile? avatar)
    {
        if (avatar is null) return null;

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(avatar.FileName)}";
        var filePath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await avatar.CopyToAsync(stream);

        return $"/uploads/avatars/{fileName}";
    }
}
