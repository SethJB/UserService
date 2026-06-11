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
        _sut = new UsersController(_serviceMock.Object);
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

    [Fact]
    public async Task SignIn_ValidCredentials_Returns202WithMessage()
    {
        var dto = new SignInDto { Email = "john@example.com", Password = "P@ssword123" };
        _serviceMock.Setup(s => s.InitiateSignInAsync(dto)).Returns(Task.CompletedTask);

        var result = await _sut.SignIn(dto);

        var accepted = result.Should().BeOfType<AcceptedResult>().Subject;
        accepted.StatusCode.Should().Be(202);
    }

    [Fact]
    public async Task SignIn_InvalidCredentials_Returns401()
    {
        var dto = new SignInDto { Email = "john@example.com", Password = "WrongPass!" };
        _serviceMock.Setup(s => s.InitiateSignInAsync(dto)).ThrowsAsync(new UnauthorizedAccessException());

        var result = await _sut.SignIn(dto);

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task SignIn_CallsServiceWithDto()
    {
        var dto = new SignInDto { Email = "john@example.com", Password = "P@ssword123" };
        _serviceMock.Setup(s => s.InitiateSignInAsync(dto)).Returns(Task.CompletedTask);

        await _sut.SignIn(dto);

        _serviceMock.Verify(s => s.InitiateSignInAsync(dto), Times.Once);
    }

    [Fact]
    public async Task SignIn_Returns401WithMessage()
    {
        var dto = new SignInDto { Email = "nobody@example.com", Password = "any" };
        _serviceMock.Setup(s => s.InitiateSignInAsync(dto)).ThrowsAsync(new UnauthorizedAccessException());

        var result = await _sut.SignIn(dto);

        var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorized.Value.Should().BeEquivalentTo(new { message = "Invalid email or password." });
    }

    // --- VerifySignIn ---

    [Fact]
    public async Task VerifySignIn_ValidCode_Returns200WithUser()
    {
        var dto = new VerifyLoginCodeDto { Email = "john@example.com", Code = "123456" };
        var response = SampleResponse();
        _serviceMock.Setup(s => s.VerifySignInAsync(dto)).ReturnsAsync(response);

        var result = await _sut.VerifySignIn(dto);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().BeEquivalentTo(response);
    }

    [Fact]
    public async Task VerifySignIn_InvalidCode_Returns401()
    {
        var dto = new VerifyLoginCodeDto { Email = "john@example.com", Code = "000000" };
        _serviceMock.Setup(s => s.VerifySignInAsync(dto)).ThrowsAsync(new UnauthorizedAccessException());

        var result = await _sut.VerifySignIn(dto);

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task VerifySignIn_Returns401WithMessage()
    {
        var dto = new VerifyLoginCodeDto { Email = "john@example.com", Code = "000000" };
        _serviceMock.Setup(s => s.VerifySignInAsync(dto)).ThrowsAsync(new UnauthorizedAccessException());

        var result = await _sut.VerifySignIn(dto);

        var unauthorized = result.Should().BeOfType<UnauthorizedObjectResult>().Subject;
        unauthorized.Value.Should().BeEquivalentTo(new { message = "Invalid or expired verification code." });
    }

    [Fact]
    public async Task VerifySignIn_CallsServiceWithDto()
    {
        var dto = new VerifyLoginCodeDto { Email = "john@example.com", Code = "123456" };
        _serviceMock.Setup(s => s.VerifySignInAsync(dto)).ReturnsAsync(SampleResponse());

        await _sut.VerifySignIn(dto);

        _serviceMock.Verify(s => s.VerifySignInAsync(dto), Times.Once);
    }
}
