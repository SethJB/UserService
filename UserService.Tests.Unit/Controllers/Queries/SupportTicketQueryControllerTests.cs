using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UserService.API.Controllers.Queries;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit.Controllers.Queries;

public class SupportTicketQueryControllerTests
{
    private readonly Mock<ISupportTicketService> _serviceMock;
    private readonly SupportTicketQueryController _sut;
    private static readonly Guid Me = Guid.NewGuid();

    public SupportTicketQueryControllerTests()
    {
        _serviceMock = new Mock<ISupportTicketService>();
        var users = new Mock<IUserService>();
        users.Setup(u => u.GetUserAsync(Me)).ReturnsAsync(new UserResponseDto { Id = Me, Email = "user@example.com" });
        _sut = new SupportTicketQueryController(_serviceMock.Object, users.Object).SignedInAs(Me);
    }

    private static SupportTicketResponseDto SampleResponse(Guid? id = null, int ticketNumber = 1) => new()
    {
        Id = id ?? Guid.NewGuid(),
        TicketNumber = ticketNumber,
        Subject = "Test Subject",
        Description = "Test Description",
        UserId = Me,
        UserEmail = "user@example.com",
        UserFirstName = "Test",
        UserLastName = "User",
        CreatedAt = DateTime.UtcNow
    };

    // --- GetTicket ---

    [Fact]
    public async Task GetTicket_TicketExists_Returns200WithBody()
    {
        var id = Guid.NewGuid();
        var response = SampleResponse(id);
        _serviceMock.Setup(s => s.GetTicketAsync(id)).ReturnsAsync(response);

        var result = await _sut.GetTicket(id);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().BeEquivalentTo(response);
    }

    [Fact]
    public async Task GetTicket_TicketNotFound_Returns404()
    {
        _serviceMock.Setup(s => s.GetTicketAsync(It.IsAny<Guid>())).ReturnsAsync((SupportTicketResponseDto?)null);

        var result = await _sut.GetTicket(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    // --- GetTicketByNumber ---

    [Fact]
    public async Task GetTicketByNumber_TicketExists_Returns200WithCorrectNumber()
    {
        var response = SampleResponse(ticketNumber: 5);
        _serviceMock.Setup(s => s.GetTicketByNumberAsync(5)).ReturnsAsync(response);

        var result = await _sut.GetTicketByNumber(5);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ((SupportTicketResponseDto)ok.Value!).TicketNumber.Should().Be(5);
    }

    [Fact]
    public async Task GetTicketByNumber_TicketNotFound_Returns404()
    {
        _serviceMock.Setup(s => s.GetTicketByNumberAsync(It.IsAny<int>())).ReturnsAsync((SupportTicketResponseDto?)null);

        var result = await _sut.GetTicketByNumber(999);

        result.Should().BeOfType<NotFoundResult>();
    }

    // --- GetTicketsByEmail ---

    [Fact]
    public async Task GetTicketsByEmail_TicketsExist_Returns200WithList()
    {
        var tickets = new List<SupportTicketResponseDto> { SampleResponse(ticketNumber: 1), SampleResponse(ticketNumber: 2) };
        _serviceMock.Setup(s => s.GetTicketsByEmailAsync("user@example.com")).ReturnsAsync(tickets);

        var result = await _sut.GetTicketsByEmail("user@example.com");

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeEquivalentTo(tickets);
    }

    [Fact]
    public async Task GetTicketsByEmail_NoTickets_Returns200WithEmptyList()
    {
        _serviceMock.Setup(s => s.GetTicketsByEmailAsync(It.IsAny<string>())).ReturnsAsync(new List<SupportTicketResponseDto>());

        var result = await _sut.GetTicketsByEmail("user@example.com");

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeEquivalentTo(new List<SupportTicketResponseDto>());
    }

    // --- Ownership ---

    [Fact]
    public async Task GetTicket_SomeoneElsesTicket_Returns404()
    {
        var theirs = SampleResponse();
        theirs.UserId = Guid.NewGuid();
        _serviceMock.Setup(s => s.GetTicketAsync(theirs.Id)).ReturnsAsync(theirs);

        (await _sut.GetTicket(theirs.Id)).Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetTicketsByEmail_SomeoneElsesEmail_IsForbidden() =>
        (await _sut.GetTicketsByEmail("other@example.com")).Should().BeOfType<ForbidResult>();
}
