using UserService.Core.DTOs;

namespace UserService.Core.Interfaces;

public interface IUserService
{
    Task<UserResponseDto> CreateUserAsync(UserDto dto);
    Task<UserResponseDto> UpdateUserAsync(Guid id, UserDto dto);
    Task ChangePasswordAsync(Guid id, ChangePasswordDto dto);
    Task<UserResponseDto?> GetUserAsync(Guid id);
    Task MarkTutorialSeenAsync(Guid id);
    Task<UserResponseDto> SignInAsync(SignInDto dto);
    Task InitiateSignInAsync(SignInDto dto);
    Task<UserResponseDto> VerifySignInAsync(VerifyLoginCodeDto dto);
}
