using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UserService.API.Controllers.Commands;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit.Controllers.Commands;

public class UserProfileCommandControllerTests
{
    private readonly Mock<IUserProfileService> _serviceMock;
    private readonly Mock<IWebHostEnvironment> _envMock;
    private readonly UserProfileController _sut;
    private static readonly Guid Me = Guid.NewGuid();

    public UserProfileCommandControllerTests()
    {
        _serviceMock = new Mock<IUserProfileService>();
        _envMock = new Mock<IWebHostEnvironment>();
        _envMock.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
        _sut = new UserProfileController(_serviceMock.Object, _envMock.Object).SignedInAs(Me);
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

    // --- CreateUserProfile ---

    [Fact]
    public async Task CreateUserProfile_Success_Returns201WithBody()
    {
        var dto = new UserProfileDto { UserId = Guid.NewGuid(), DisplayName = "Test" };
        var created = SampleResponse();
        _serviceMock.Setup(s => s.CreateUserProfileAsync(dto, null)).ReturnsAsync(created);

        var result = await _sut.CreateUserProfile(dto, null);

        var createdAt = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdAt.StatusCode.Should().Be(201);
        createdAt.Value.Should().BeEquivalentTo(created);
        createdAt.ActionName.Should().Be("GetUserProfile");
        createdAt.RouteValues!["id"].Should().Be(created.Id);
    }

    [Fact]
    public async Task CreateUserProfile_UserNotFound_Returns404()
    {
        var dto = new UserProfileDto { UserId = Guid.NewGuid(), DisplayName = "Test" };
        _serviceMock.Setup(s => s.CreateUserProfileAsync(dto, null))
            .ThrowsAsync(new KeyNotFoundException("User not found."));

        var result = await _sut.CreateUserProfile(dto, null);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task CreateUserProfile_ProfileAlreadyExists_Returns409()
    {
        var dto = new UserProfileDto { UserId = Guid.NewGuid(), DisplayName = "Test" };
        _serviceMock.Setup(s => s.CreateUserProfileAsync(dto, null))
            .ThrowsAsync(new InvalidOperationException("A user profile already exists."));

        var result = await _sut.CreateUserProfile(dto, null);

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task CreateUserProfile_CallsServiceWithDto()
    {
        var dto = new UserProfileDto { UserId = Guid.NewGuid(), DisplayName = "Test" };
        _serviceMock.Setup(s => s.CreateUserProfileAsync(dto, null)).ReturnsAsync(SampleResponse());

        await _sut.CreateUserProfile(dto, null);

        _serviceMock.Verify(s => s.CreateUserProfileAsync(dto, null), Times.Once);
    }

    // --- UpdateUserProfile ---

    private Guid Mine()
    {
        var id = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetUserProfileAsync(id)).ReturnsAsync(SampleResponse(id));
        return id;
    }


    [Fact]
    public async Task UpdateUserProfile_Success_Returns200WithBody()
    {
        var id = Mine();
        var dto = new UserProfileDto { DisplayName = "Updated" };
        var updated = SampleResponse(id);
        _serviceMock.Setup(s => s.UpdateUserProfileAsync(id, dto, null)).ReturnsAsync(updated);

        var result = await _sut.UpdateUserProfile(id, dto, null);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().BeEquivalentTo(updated);
    }

    [Fact]
    public async Task UpdateUserProfile_ProfileNotFound_Returns404()
    {
        var id = Mine();
        var dto = new UserProfileDto { DisplayName = "X" };
        _serviceMock.Setup(s => s.UpdateUserProfileAsync(id, dto, null))
            .ThrowsAsync(new KeyNotFoundException());

        var result = await _sut.UpdateUserProfile(id, dto, null);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateUserProfile_CallsServiceWithCorrectIdAndDto()
    {
        var id = Mine();
        var dto = new UserProfileDto { Bio = "New bio." };
        _serviceMock.Setup(s => s.UpdateUserProfileAsync(id, dto, null)).ReturnsAsync(SampleResponse(id));

        await _sut.UpdateUserProfile(id, dto, null);

        _serviceMock.Verify(s => s.UpdateUserProfileAsync(id, dto, null), Times.Once);
    }

    [Fact]
    public async Task UpdateUserProfile_SomeoneElsesProfile_Returns404AndChangesNothing()
    {
        var id = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetUserProfileAsync(id)).ReturnsAsync(SampleResponse(id, Guid.NewGuid()));

        var result = await _sut.UpdateUserProfile(id, new UserProfileDto { Bio = "hijack" }, null);

        result.Should().BeOfType<NotFoundResult>();
        _serviceMock.Verify(s => s.UpdateUserProfileAsync(It.IsAny<Guid>(), It.IsAny<UserProfileDto>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task CreateUserProfile_IgnoresTheUserIdInTheBody()
    {
        var dto = new UserProfileDto { UserId = Guid.NewGuid() };
        _serviceMock.Setup(s => s.CreateUserProfileAsync(dto, null)).ReturnsAsync(SampleResponse());

        await _sut.CreateUserProfile(dto, null);

        dto.UserId.Should().Be(Me);
    }

    [Fact]
    public async Task CreateUserProfile_AvatarThatIsNotAnImage_IsRejected()
    {
        var bytes = "<html><script>alert(1)</script></html>"u8.ToArray();
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "avatar", "me.png");

        var result = await _sut.CreateUserProfile(new UserProfileDto(), file);

        result.Should().BeOfType<BadRequestObjectResult>();
        _serviceMock.VerifyNoOtherCalls();
    }
}
