using FluentAssertions;
using Moq;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Core.Services;

namespace UserService.Tests.Unit.Services;

public class UserProfileServiceTests
{
    private readonly Mock<IUserProfileRepository> _userProfileRepoMock;
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly UserProfileService _sut;

    public UserProfileServiceTests()
    {
        _userProfileRepoMock = new Mock<IUserProfileRepository>();
        _userRepoMock = new Mock<IUserRepository>();
        _sut = new UserProfileService(_userProfileRepoMock.Object, _userRepoMock.Object);
    }

    private static User SampleUser(Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Username = "user",
        Email = "user@example.com",
        PasswordHash = "hash",
        FirstName = "First",
        LastName = "Last"
    };

    private static UserProfile SampleUserProfile(Guid? id = null, Guid? userId = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        UserId = userId ?? Guid.NewGuid(),
        DisplayName = "Display Name",
        Avatar = "/uploads/avatars/sample.png",
        Bio = "A short bio.",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    // --- the signed-in user's own profile ---

    [Fact]
    public async Task SaveMineAsync_NoProfileYet_CreatesOneKeepingAPartialAddress()
    {
        UserProfile? created = null;
        _userProfileRepoMock.Setup(r => r.CreateAsync(It.IsAny<UserProfile>()))
            .Callback<UserProfile>(p => created = p).ReturnsAsync((UserProfile p) => p);

        var saved = await _sut.SaveMineAsync(Guid.NewGuid(), new MyProfileDto { DisplayName = " Sam ", ZipCode = "45000" });

        saved.DisplayName.Should().Be("Sam");
        saved.ZipCode.Should().Be("45000");
        created!.Location!.City.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveMineAsync_BlankFields_ClearWhatWasThere()
    {
        var profile = SampleUserProfile();
        _userProfileRepoMock.Setup(r => r.GetByUserIdAsync(profile.UserId)).ReturnsAsync(profile);
        _userProfileRepoMock.Setup(r => r.UpdateAsync(profile)).ReturnsAsync(profile);

        var saved = await _sut.SaveMineAsync(profile.UserId, new MyProfileDto { Bio = "" });

        saved.Bio.Should().BeNull();
        saved.DisplayName.Should().BeNull();
        saved.Avatar.Should().Be("/uploads/avatars/sample.png");
        profile.Location.Should().BeNull();
    }

    // --- CreateUserProfileAsync ---

    [Fact]
    public async Task CreateUserProfileAsync_ValidDto_ReturnsCreatedUserProfile()
    {
        var userId = Guid.NewGuid();
        var dto = new UserProfileDto
        {
            UserId = userId,
            DisplayName = "Test User",
            Bio = "Hello!"
        };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(SampleUser(userId));
        _userProfileRepoMock.Setup(r => r.ExistsByUserIdAsync(userId)).ReturnsAsync(false);
        _userProfileRepoMock.Setup(r => r.CreateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.CreateUserProfileAsync(dto, "/uploads/avatars/test.png");

        result.Should().NotBeNull();
        result.UserId.Should().Be(userId);
        result.DisplayName.Should().Be("Test User");
        result.Avatar.Should().Be("/uploads/avatars/test.png");
        result.Bio.Should().Be("Hello!");
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateUserProfileAsync_UserNotFound_ThrowsKeyNotFoundException()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

        await _sut.Invoking(s => s.CreateUserProfileAsync(new UserProfileDto { UserId = Guid.NewGuid() }))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task CreateUserProfileAsync_UserProfileAlreadyExists_ThrowsInvalidOperationException()
    {
        var userId = Guid.NewGuid();
        _userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(SampleUser(userId));
        _userProfileRepoMock.Setup(r => r.ExistsByUserIdAsync(userId)).ReturnsAsync(true);

        await _sut.Invoking(s => s.CreateUserProfileAsync(new UserProfileDto { UserId = userId }))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task CreateUserProfileAsync_NullOptionalFields_CreatesUserProfileWithNulls()
    {
        var userId = Guid.NewGuid();
        var dto = new UserProfileDto { UserId = userId };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(SampleUser(userId));
        _userProfileRepoMock.Setup(r => r.ExistsByUserIdAsync(userId)).ReturnsAsync(false);
        _userProfileRepoMock.Setup(r => r.CreateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.CreateUserProfileAsync(dto);

        result.DisplayName.Should().BeNull();
        result.Avatar.Should().BeNull();
        result.Bio.Should().BeNull();
    }

    // --- UpdateUserProfileAsync ---

    [Fact]
    public async Task UpdateUserProfileAsync_UserProfileNotFound_ThrowsKeyNotFoundException()
    {
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((UserProfile?)null);

        await _sut.Invoking(s => s.UpdateUserProfileAsync(Guid.NewGuid(), new UserProfileDto()))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task UpdateUserProfileAsync_UpdatesProvidedFields()
    {
        var profileId = Guid.NewGuid();
        var existing = SampleUserProfile(profileId);
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(profileId)).ReturnsAsync(existing);
        _userProfileRepoMock.Setup(r => r.UpdateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var dto = new UserProfileDto { DisplayName = "New Name", Bio = "Updated bio." };
        var result = await _sut.UpdateUserProfileAsync(profileId, dto);

        result.DisplayName.Should().Be("New Name");
        result.Bio.Should().Be("Updated bio.");
    }

    [Fact]
    public async Task UpdateUserProfileAsync_OnlyUpdatesNonNullFields()
    {
        var profileId = Guid.NewGuid();
        var existing = SampleUserProfile(profileId);
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(profileId)).ReturnsAsync(existing);
        _userProfileRepoMock.Setup(r => r.UpdateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.UpdateUserProfileAsync(profileId, new UserProfileDto { DisplayName = "Changed" });

        result.DisplayName.Should().Be("Changed");
    }

    [Fact]
    public async Task UpdateUserProfileAsync_SetsUpdatedAt()
    {
        var profileId = Guid.NewGuid();
        var existing = SampleUserProfile(profileId);
        var before = existing.UpdatedAt;
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(profileId)).ReturnsAsync(existing);
        _userProfileRepoMock.Setup(r => r.UpdateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.UpdateUserProfileAsync(profileId, new UserProfileDto { DisplayName = "X" });

        result.UpdatedAt.Should().BeOnOrAfter(before);
    }

    [Fact]
    public async Task UpdateUserProfileAsync_WithAvatarPath_UpdatesAvatar()
    {
        var profileId = Guid.NewGuid();
        var existing = SampleUserProfile(profileId);
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(profileId)).ReturnsAsync(existing);
        _userProfileRepoMock.Setup(r => r.UpdateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.UpdateUserProfileAsync(profileId, new UserProfileDto(), "/uploads/avatars/new.png");

        result.Avatar.Should().Be("/uploads/avatars/new.png");
    }

    // --- GetUserProfileAsync ---

    [Fact]
    public async Task GetUserProfileAsync_UserProfileExists_ReturnsDto()
    {
        var profileId = Guid.NewGuid();
        var userProfile = SampleUserProfile(profileId);
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(profileId)).ReturnsAsync(userProfile);

        var result = await _sut.GetUserProfileAsync(profileId);

        result.Should().NotBeNull();
        result!.Id.Should().Be(profileId);
    }

    [Fact]
    public async Task GetUserProfileAsync_UserProfileNotFound_ReturnsNull()
    {
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((UserProfile?)null);

        var result = await _sut.GetUserProfileAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    // --- GetUserProfileByUserIdAsync ---

    [Fact]
    public async Task GetUserProfileByUserIdAsync_UserProfileExists_ReturnsDto()
    {
        var userId = Guid.NewGuid();
        var userProfile = SampleUserProfile(userId: userId);
        _userProfileRepoMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(userProfile);

        var result = await _sut.GetUserProfileByUserIdAsync(userId);

        result.Should().NotBeNull();
        result!.UserId.Should().Be(userId);
    }

    [Fact]
    public async Task GetUserProfileByUserIdAsync_UserProfileNotFound_ReturnsNull()
    {
        _userProfileRepoMock.Setup(r => r.GetByUserIdAsync(It.IsAny<Guid>())).ReturnsAsync((UserProfile?)null);

        var result = await _sut.GetUserProfileByUserIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    // --- Location ---

    [Fact]
    public async Task CreateUserProfileAsync_WithLocation_MapsLocationToResponse()
    {
        var userId = Guid.NewGuid();
        var user = SampleUser(userId);
        var dto = new UserProfileDto
        {
            UserId = userId,
            DisplayName = "With Location",
            Location = new LocationDto
            {
                AddressLine1 = "123 Main St",
                AddressLine2 = "Apt 4B",
                City = "Springfield",
                State = "IL",
                ZipCode = "62701"
            }
        };
        _userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);
        _userProfileRepoMock.Setup(r => r.ExistsByUserIdAsync(userId)).ReturnsAsync(false);
        _userProfileRepoMock.Setup(r => r.CreateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.CreateUserProfileAsync(dto);

        result.Location.Should().NotBeNull();
        result.Location!.AddressLine1.Should().Be("123 Main St");
        result.Location.AddressLine2.Should().Be("Apt 4B");
        result.Location.City.Should().Be("Springfield");
        result.Location.State.Should().Be("IL");
        result.Location.ZipCode.Should().Be("62701");
    }

    [Fact]
    public async Task CreateUserProfileAsync_WithoutLocation_LocationIsNull()
    {
        var userId = Guid.NewGuid();
        var user = SampleUser(userId);
        var dto = new UserProfileDto { UserId = userId };
        _userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);
        _userProfileRepoMock.Setup(r => r.ExistsByUserIdAsync(userId)).ReturnsAsync(false);
        _userProfileRepoMock.Setup(r => r.CreateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var result = await _sut.CreateUserProfileAsync(dto);

        result.Location.Should().BeNull();
    }

    [Fact]
    public async Task UpdateUserProfileAsync_WithLocation_UpdatesLocation()
    {
        var profileId = Guid.NewGuid();
        var existing = SampleUserProfile(profileId);
        _userProfileRepoMock.Setup(r => r.GetByIdAsync(profileId)).ReturnsAsync(existing);
        _userProfileRepoMock.Setup(r => r.UpdateAsync(It.IsAny<UserProfile>())).ReturnsAsync((UserProfile p) => p);

        var dto = new UserProfileDto
        {
            Location = new LocationDto
            {
                AddressLine1 = "456 Elm St",
                City = "Shelbyville",
                State = "IL",
                ZipCode = "62565"
            }
        };

        var result = await _sut.UpdateUserProfileAsync(profileId, dto);

        result.Location.Should().NotBeNull();
        result.Location!.AddressLine1.Should().Be("456 Elm St");
        result.Location.City.Should().Be("Shelbyville");
    }
}
