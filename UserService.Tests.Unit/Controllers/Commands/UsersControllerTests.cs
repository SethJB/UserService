using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UserService.API.Controllers.Commands;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit.Controllers.Commands;

public class UsersControllerTests
{
    private readonly Mock<IUserService> _serviceMock;
    private readonly UsersController _sut;

    public UsersControllerTests()
    {
        _serviceMock = new Mock<IUserService>();
        _sut = new UsersController(_serviceMock.Object, TestAuth.Issuer()).SignedInAs(Guid.NewGuid());
    }

    private static UserResponseDto SampleResponse(Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Username = "johndoe",
        Email = "john@example.com",
        FirstName = "John",
        LastName = "Doe",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    // --- SignIn ---

    private static SignInDto Credentials() => new() { Identifier = "john@example.com", Password = "P@ssword123" };

    [Fact]
    public async Task SignIn_ValidCredentials_ReturnsUserAndSetsHttpOnlyCookie()
    {
        var dto = Credentials();
        var response = SampleResponse();
        _serviceMock.Setup(s => s.SignInAsync(dto)).ReturnsAsync(response);

        var result = await _sut.SignIn(dto);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(response);
        var cookie = _sut.Response.Headers.SetCookie.ToString();
        cookie.Should().StartWith("pp_auth=").And.Contain("httponly").And.Contain("samesite=lax");
    }

    [Fact]
    public async Task SignIn_InvalidCredentials_Returns401WithMessageAndNoCookie()
    {
        var dto = Credentials();
        _serviceMock.Setup(s => s.SignInAsync(dto)).ThrowsAsync(new UnauthorizedAccessException());

        var result = await _sut.SignIn(dto);

        result.Should().BeOfType<UnauthorizedObjectResult>()
            .Which.Value.Should().BeEquivalentTo(new { message = "Invalid email, phone number or password." });
        _sut.Response.Headers.SetCookie.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task ChangePassword_SomeoneElsesAccount_IsForbidden()
    {
        var result = await _sut.ChangePassword(Guid.NewGuid(), new ChangePasswordDto());

        result.Should().BeOfType<ForbidResult>();
        _serviceMock.VerifyNoOtherCalls();
    }
}
