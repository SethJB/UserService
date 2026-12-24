using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UserService.API.Controllers.Queries;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit.Controllers.Queries;

public class UserProfileQueryControllerTests
{
    private readonly Mock<IUserProfileService> _serviceMock;
    private readonly UserProfileQueryController _sut;
    private static readonly Guid Me = Guid.NewGuid();

    public UserProfileQueryControllerTests()
    {
        _serviceMock = new Mock<IUserProfileService>();
        _sut = new UserProfileQueryController(_serviceMock.Object).SignedInAs(Me);
    }

    private static UserProfileResponseDto SampleResponse(Guid? id = null, Guid? userId = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        UserId = userId ?? Me,
        DisplayName = "Test User",
        Avatar = "/uploads/avatars/sample.png",
        Bio = "A short bio.",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    // --- GetUserProfile ---

    [Fact]
    public async Task GetUserProfile_ProfileExists_Returns200WithBody()
    {
        var id = Guid.NewGuid();
        var profile = SampleResponse(id);
        _serviceMock.Setup(s => s.GetUserProfileAsync(id)).ReturnsAsync(profile);

        var result = await _sut.GetUserProfile(id);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().BeEquivalentTo(profile);
    }

    [Fact]
    public async Task GetUserProfile_ProfileNotFound_Returns404()
    {
        _serviceMock.Setup(s => s.GetUserProfileAsync(It.IsAny<Guid>())).ReturnsAsync((UserProfileResponseDto?)null);

        var result = await _sut.GetUserProfile(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetUserProfile_CallsServiceWithCorrectId()
    {
        var id = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetUserProfileAsync(id)).ReturnsAsync(SampleResponse(id));

        await _sut.GetUserProfile(id);

        _serviceMock.Verify(s => s.GetUserProfileAsync(id), Times.Once);
    }

    // --- GetUserProfileByUserId ---

    [Fact]
    public async Task GetUserProfileByUserId_ProfileExists_Returns200WithBody()
    {
        var userId = Me;
        var profile = SampleResponse(userId: userId);
        _serviceMock.Setup(s => s.GetUserProfileByUserIdAsync(userId)).ReturnsAsync(profile);

        var result = await _sut.GetUserProfileByUserId(userId);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().BeEquivalentTo(profile);
    }

    [Fact]
    public async Task GetUserProfileByUserId_ProfileNotFound_Returns404()
    {
        _serviceMock.Setup(s => s.GetUserProfileByUserIdAsync(It.IsAny<Guid>())).ReturnsAsync((UserProfileResponseDto?)null);

        var result = await _sut.GetUserProfileByUserId(Me);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetUserProfileByUserId_CallsServiceWithCorrectUserId()
    {
        var userId = Me;
        _serviceMock.Setup(s => s.GetUserProfileByUserIdAsync(userId)).ReturnsAsync(SampleResponse(userId: userId));

        await _sut.GetUserProfileByUserId(userId);

        _serviceMock.Verify(s => s.GetUserProfileByUserIdAsync(userId), Times.Once);
    }

    [Fact]
    public async Task SomeoneElsesProfile_IsHidden()
    {
        var theirs = SampleResponse(userId: Guid.NewGuid());
        _serviceMock.Setup(s => s.GetUserProfileAsync(theirs.Id)).ReturnsAsync(theirs);

        (await _sut.GetUserProfile(theirs.Id)).Should().BeOfType<NotFoundResult>();
        (await _sut.GetUserProfileByUserId(theirs.UserId)).Should().BeOfType<ForbidResult>();
    }
}
