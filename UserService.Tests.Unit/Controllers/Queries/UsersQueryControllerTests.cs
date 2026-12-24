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

        var result = await new UsersQueryController(_service.Object).SignedInAs(user.Id).GetUser(user.Id);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(user);
    }

    [Fact]
    public async Task GetUser_unknown_id_returns_404()
    {
        var id = Guid.NewGuid();
        (await new UsersQueryController(_service.Object).SignedInAs(id).GetUser(id)).Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetUser_someone_elses_id_is_forbidden() =>
        (await new UsersQueryController(_service.Object).SignedInAs(Guid.NewGuid()).GetUser(Guid.NewGuid()))
            .Should().BeOfType<ForbidResult>();
}
