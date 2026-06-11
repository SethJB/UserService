using UserService.Core.DTOs;

namespace UserService.Core.Interfaces;

public interface IUserProfileService
{
    Task<UserProfileResponseDto> CreateUserProfileAsync(UserProfileDto dto, string? avatarPath = null);
    Task<UserProfileResponseDto> UpdateUserProfileAsync(Guid id, UserProfileDto dto, string? avatarPath = null);
    Task<UserProfileResponseDto?> GetUserProfileAsync(Guid id);
    Task<UserProfileResponseDto?> GetUserProfileByUserIdAsync(Guid userId);
}
