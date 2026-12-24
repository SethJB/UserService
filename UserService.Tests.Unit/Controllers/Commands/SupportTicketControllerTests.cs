using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UserService.API.Controllers.Commands;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit.Controllers.Commands;

public class SupportTicketControllerTests
{
    private readonly Mock<ISupportTicketService> _serviceMock;
    private readonly SupportTicketController _sut;
    private readonly UserResponseDto _me = new() { Id = Guid.NewGuid(), Email = "me@example.com" };

    public SupportTicketControllerTests()
    {
        _serviceMock = new Mock<ISupportTicketService>();
        var users = new Mock<IUserService>();
        users.Setup(u => u.GetUserAsync(_me.Id)).ReturnsAsync(_me);
        _sut = new SupportTicketController(_serviceMock.Object, users.Object).SignedInAs(_me.Id);
    }

    private static SupportTicketResponseDto SampleResponse(int ticketNumber = 1) => new()
    {
        Id = Guid.NewGuid(),
        TicketNumber = ticketNumber,
        Subject = "Test Subject",
        Description = "Test Description",
        UserEmail = "user@example.com",
        UserFirstName = "Test",
        UserLastName = "User",
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task CreateTicket_ValidDto_Returns201WithBody()
    {
        var dto = new CreateSupportTicketDto
        {
            Subject = "Help needed",
            Description = "Please help me."
        };
        var created = SampleResponse(ticketNumber: 1);
        _serviceMock.Setup(s => s.CreateTicketAsync(dto, _me)).ReturnsAsync(created);

        var result = await _sut.CreateTicket(dto);

        var createdAt = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdAt.StatusCode.Should().Be(201);
        createdAt.Value.Should().BeEquivalentTo(created);
        createdAt.ActionName.Should().Be("GetTicket");
        createdAt.RouteValues!["id"].Should().Be(created.Id);
    }

    [Fact]
    public async Task CreateTicket_CallsServiceWithDto()
    {
        var dto = new CreateSupportTicketDto
        {
            Subject = "Test", Description = "Test"
        };
        _serviceMock.Setup(s => s.CreateTicketAsync(dto, _me)).ReturnsAsync(SampleResponse());

        await _sut.CreateTicket(dto);

        _serviceMock.Verify(s => s.CreateTicketAsync(dto, _me), Times.Once);
    }
}
