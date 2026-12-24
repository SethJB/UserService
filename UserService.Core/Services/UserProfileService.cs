using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;

namespace UserService.Core.Services;

public class UserProfileService : IUserProfileService
{
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly IUserRepository _userRepository;

    public UserProfileService(IUserProfileRepository userProfileRepository, IUserRepository userRepository)
    {
        _userProfileRepository = userProfileRepository;
        _userRepository = userRepository;
    }

    public async Task<UserProfileResponseDto> CreateUserProfileAsync(UserProfileDto dto, string? avatarPath = null)
    {
        var userExists = await _userRepository.GetByIdAsync(dto.UserId);
        if (userExists is null)
            throw new KeyNotFoundException($"User with id '{dto.UserId}' not found.");

        if (await _userProfileRepository.ExistsByUserIdAsync(dto.UserId))
            throw new InvalidOperationException($"A user profile for user '{dto.UserId}' already exists.");

        var now = DateTime.UtcNow;
        var userProfile = new UserProfile
        {
            Id = Guid.NewGuid(),
            UserId = dto.UserId,
            DisplayName = dto.DisplayName,
            Avatar = avatarPath,
            Bio = dto.Bio,
            Location = dto.Location is null ? null : new Location
            {
                AddressLine1 = dto.Location.AddressLine1,
                AddressLine2 = dto.Location.AddressLine2,
                City = dto.Location.City,
                State = dto.Location.State,
                ZipCode = dto.Location.ZipCode
            },
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await _userProfileRepository.CreateAsync(userProfile);
        return MapToResponse(created);
    }

    public async Task<UserProfileResponseDto> UpdateUserProfileAsync(Guid id, UserProfileDto dto, string? avatarPath = null)
    {
        var userProfile = await _userProfileRepository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"User profile with id '{id}' not found.");

        if (dto.DisplayName is not null)
            userProfile.DisplayName = dto.DisplayName;

        if (avatarPath is not null)
            userProfile.Avatar = avatarPath;

        if (dto.Bio is not null)
            userProfile.Bio = dto.Bio;

        if (dto.Location is not null)
            userProfile.Location = new Location
            {
                AddressLine1 = dto.Location.AddressLine1,
                AddressLine2 = dto.Location.AddressLine2,
                City = dto.Location.City,
                State = dto.Location.State,
                ZipCode = dto.Location.ZipCode
            };

        userProfile.UpdatedAt = DateTime.UtcNow;

        var updated = await _userProfileRepository.UpdateAsync(userProfile);
        return MapToResponse(updated);
    }

    public async Task<UserProfileResponseDto?> GetUserProfileAsync(Guid id)
    {
        var userProfile = await _userProfileRepository.GetByIdAsync(id);
        return userProfile is null ? null : MapToResponse(userProfile);
    }

    public async Task<UserProfileResponseDto?> GetUserProfileByUserIdAsync(Guid userId)
    {
        var userProfile = await _userProfileRepository.GetByUserIdAsync(userId);
        return userProfile is null ? null : MapToResponse(userProfile);
    }

    public async Task<MyProfileDto> GetMineAsync(Guid userId) =>
        ToMine(await _userProfileRepository.GetByUserIdAsync(userId));

    public async Task<MyProfileDto> SaveMineAsync(Guid userId, MyProfileDto dto)
    {
        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        var profile = await FindOrNewAsync(userId);
        profile.DisplayName = Clean(dto.DisplayName);
        profile.Bio = Clean(dto.Bio);

        string?[] address = [dto.AddressLine1, dto.AddressLine2, dto.City, dto.State, dto.ZipCode];
        profile.Location = address.All(string.IsNullOrWhiteSpace) ? null : new Location
        {
            AddressLine1 = Clean(dto.AddressLine1) ?? string.Empty,
            AddressLine2 = Clean(dto.AddressLine2),
            City = Clean(dto.City) ?? string.Empty,
            State = Clean(dto.State) ?? string.Empty,
            ZipCode = Clean(dto.ZipCode) ?? string.Empty,
        };

        return ToMine(await StoreAsync(profile));
    }

    public async Task<string?> SetAvatarAsync(Guid userId, string avatarPath)
    {
        var profile = await FindOrNewAsync(userId);
        var replaced = profile.Avatar;
        profile.Avatar = avatarPath;
        await StoreAsync(profile);
        return replaced;
    }

    // A new profile has no id until it is stored.
    private async Task<UserProfile> FindOrNewAsync(Guid userId) =>
        await _userProfileRepository.GetByUserIdAsync(userId)
        ?? new UserProfile { UserId = userId, CreatedAt = DateTime.UtcNow };

    private Task<UserProfile> StoreAsync(UserProfile profile)
    {
        profile.UpdatedAt = DateTime.UtcNow;
        if (profile.Id != Guid.Empty) return _userProfileRepository.UpdateAsync(profile);

        profile.Id = Guid.NewGuid();
        return _userProfileRepository.CreateAsync(profile);
    }

    private static MyProfileDto ToMine(UserProfile? profile) => new()
    {
        DisplayName = profile?.DisplayName,
        Bio = profile?.Bio,
        AddressLine1 = profile?.Location?.AddressLine1,
        AddressLine2 = profile?.Location?.AddressLine2,
        City = profile?.Location?.City,
        State = profile?.Location?.State,
        ZipCode = profile?.Location?.ZipCode,
        Avatar = profile?.Avatar,
    };

    private static UserProfileResponseDto MapToResponse(UserProfile userProfile) => new()
    {
        Id = userProfile.Id,
        UserId = userProfile.UserId,
        DisplayName = userProfile.DisplayName,
        Avatar = userProfile.Avatar,
        Bio = userProfile.Bio,
        Location = userProfile.Location is null ? null : new LocationDto
        {
            AddressLine1 = userProfile.Location.AddressLine1,
            AddressLine2 = userProfile.Location.AddressLine2,
            City = userProfile.Location.City,
            State = userProfile.Location.State,
            ZipCode = userProfile.Location.ZipCode
        },
        CreatedAt = userProfile.CreatedAt,
        UpdatedAt = userProfile.UpdatedAt
    };
}
