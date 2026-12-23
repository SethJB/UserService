using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UserService.API.Controllers.Queries;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit.Controllers.Queries;

public class UsersQueryControllerTests
{
    private readonly Mock<IUserService> _service = new();

    [Fact]
    public async Task GetUser_returns_200_with_the_user()
    {
        var user = new UserResponseDto { Id = Guid.NewGuid() };
        _service.Setup(s => s.GetUserAsync(user.Id)).ReturnsAsync(user);

        var result = await new UsersQueryController(_service.Object).GetUser(user.Id);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(user);
    }

    [Fact]
    public async Task GetUser_unknown_id_returns_404() =>
        (await new UsersQueryController(_service.Object).GetUser(Guid.NewGuid())).Should().BeOfType<NotFoundResult>();
}
