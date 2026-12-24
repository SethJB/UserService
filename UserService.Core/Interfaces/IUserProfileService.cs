using UserService.Core.DTOs;

namespace UserService.Core.Interfaces;

public interface IUserProfileService
{
    Task<UserProfileResponseDto> CreateUserProfileAsync(UserProfileDto dto, string? avatarPath = null);
    Task<UserProfileResponseDto> UpdateUserProfileAsync(Guid id, UserProfileDto dto, string? avatarPath = null);
    Task<UserProfileResponseDto?> GetUserProfileAsync(Guid id);
    Task<UserProfileResponseDto?> GetUserProfileByUserIdAsync(Guid userId);
    /// <summary>Blank when nothing has been saved yet.</summary>
    Task<MyProfileDto> GetMineAsync(Guid userId);
    Task<MyProfileDto> SaveMineAsync(Guid userId, MyProfileDto dto);
    /// <summary>Returns the address of the picture that was replaced, if there was one.</summary>
    Task<string?> SetAvatarAsync(Guid userId, string avatarPath);
}
