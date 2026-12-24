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
        dto.UserId = User.UserId();
        if (avatar is not null && await ImageExtensionAsync(avatar) is null)
            return BadRequest(new { message = BadAvatar });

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
        var existing = await _userProfileService.GetUserProfileAsync(id);
        if (existing is null || existing.UserId != User.UserId())
            return NotFound();

        dto.UserId = existing.UserId;
        if (avatar is not null && await ImageExtensionAsync(avatar) is null)
            return BadRequest(new { message = BadAvatar });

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

    [HttpPut("me")]
    public async Task<IActionResult> SaveMine(MyProfileDto dto) =>
        Ok(await _userProfileService.SaveMineAsync(User.UserId(), dto));

    [HttpPut("me/avatar")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SaveMyAvatar(IFormFile avatar)
    {
        if (await ImageExtensionAsync(avatar) is null)
            return BadRequest(new { message = BadAvatar });

        var path = (await SaveAvatarAsync(avatar))!;
        DeleteAvatarFile(await _userProfileService.SetAvatarAsync(User.UserId(), path));
        return Ok(new { avatar = path });
    }

    private void DeleteAvatarFile(string? path)
    {
        if (path?.StartsWith("/uploads/avatars/", StringComparison.Ordinal) != true) return;
        // Only the name is used, so a stored path cannot reach outside the folder.
        System.IO.File.Delete(Path.Combine(_env.WebRootPath, "uploads", "avatars", Path.GetFileName(path)));
    }

    private const string BadAvatar = "Avatar must be a JPEG, PNG or WebP image of 5 MB or less.";
    private const long MaxAvatarBytes = 5 * 1024 * 1024;

    /// <summary>The extension for the file's real type, or null. The client's file name is not trusted.</summary>
    private static async Task<string?> ImageExtensionAsync(IFormFile file)
    {
        if (file.Length is 0 or > MaxAvatarBytes) return null;

        var head = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);
        var bytes = head.AsSpan(0, read);

        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return ".jpg";
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (read == 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..].SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }

    private async Task<string?> SaveAvatarAsync(IFormFile? avatar)
    {
        if (avatar is null) return null;

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid()}{await ImageExtensionAsync(avatar)}";
        var filePath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await avatar.CopyToAsync(stream);

        return $"/uploads/avatars/{fileName}";
    }
}
