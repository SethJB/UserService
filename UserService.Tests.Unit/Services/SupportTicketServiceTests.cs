using FluentAssertions;
using Moq;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;
using UserService.Core.Models;
using UserService.Core.Services;

namespace UserService.Tests.Unit.Services;

public class SupportTicketServiceTests
{
    private readonly Mock<ISupportTicketRepository> _repositoryMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly SupportTicketService _sut;

    public SupportTicketServiceTests()
    {
        _repositoryMock = new Mock<ISupportTicketRepository>();
        _emailServiceMock = new Mock<IEmailService>();
        _emailServiceMock.Setup(e => e.SendSupportTicketNotificationAsync(It.IsAny<SupportTicketResponseDto>()))
            .Returns(Task.CompletedTask);
        _sut = new SupportTicketService(_repositoryMock.Object, _emailServiceMock.Object);
    }

    private static SupportTicket SampleTicket(Guid? id = null, int ticketNumber = 1) => new()
    {
        Id = id ?? Guid.NewGuid(),
        TicketNumber = ticketNumber,
        Subject = "Login issue",
        Description = "I cannot log into my account.",
        UserEmail = "user@example.com",
        UserFirstName = "Jane",
        UserLastName = "Doe",
        CreatedAt = DateTime.UtcNow
    };

    // --- CreateTicketAsync ---

    [Fact]
    public async Task CreateTicketAsync_ValidDto_ReturnsCreatedTicket()
    {
        var dto = new CreateSupportTicketDto
        {
            Subject = "Password reset",
            Description = "I need my password reset.",
            UserEmail = "jane@example.com",
            UserFirstName = "Jane",
            UserLastName = "Doe"
        };
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<SupportTicket>()))
            .ReturnsAsync((SupportTicket t) => { t.TicketNumber = 42; return t; });

        var result = await _sut.CreateTicketAsync(dto);

        result.Should().NotBeNull();
        result.Subject.Should().Be("Password reset");
        result.Description.Should().Be("I need my password reset.");
        result.UserEmail.Should().Be("jane@example.com");
        result.UserFirstName.Should().Be("Jane");
        result.UserLastName.Should().Be("Doe");
        result.TicketNumber.Should().Be(42);
        result.Id.Should().NotBeEmpty();
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task CreateTicketAsync_SetsCreatedAtToUtcNow()
    {
        var dto = new CreateSupportTicketDto
        {
            Subject = "Test", Description = "Test desc",
            UserEmail = "a@b.com", UserFirstName = "A", UserLastName = "B"
        };
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<SupportTicket>())).ReturnsAsync((SupportTicket t) => t);

        var result = await _sut.CreateTicketAsync(dto);

        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task CreateTicketAsync_CallsRepositoryWithMappedValues()
    {
        var dto = new CreateSupportTicketDto
        {
            Subject = "Billing issue",
            Description = "I was charged twice.",
            UserEmail = "test@test.com",
            UserFirstName = "Tom",
            UserLastName = "Smith"
        };
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<SupportTicket>())).ReturnsAsync((SupportTicket t) => t);

        await _sut.CreateTicketAsync(dto);

        _repositoryMock.Verify(r => r.CreateAsync(It.Is<SupportTicket>(t =>
            t.Subject == "Billing issue" &&
            t.Description == "I was charged twice." &&
            t.UserEmail == "test@test.com" &&
            t.UserFirstName == "Tom" &&
            t.UserLastName == "Smith"
        )), Times.Once);
    }

    [Fact]
    public async Task CreateTicketAsync_SendsEmailNotificationWithCreatedTicket()
    {
        var dto = new CreateSupportTicketDto
        {
            Subject = "Email test",
            Description = "Check email is sent.",
            UserEmail = "notify@example.com",
            UserFirstName = "Alice",
            UserLastName = "Smith"
        };
        _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<SupportTicket>()))
            .ReturnsAsync((SupportTicket t) => { t.TicketNumber = 10; return t; });

        var result = await _sut.CreateTicketAsync(dto);

        _emailServiceMock.Verify(e => e.SendSupportTicketNotificationAsync(
            It.Is<SupportTicketResponseDto>(r =>
                r.Subject == "Email test" &&
                r.UserEmail == "notify@example.com" &&
                r.TicketNumber == 10
            )), Times.Once);
    }

    // --- GetTicketAsync ---

    [Fact]
    public async Task GetTicketAsync_TicketExists_ReturnsDto()
    {
        var id = Guid.NewGuid();
        _repositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(SampleTicket(id));

        var result = await _sut.GetTicketAsync(id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(id);
    }

    [Fact]
    public async Task GetTicketAsync_TicketNotFound_ReturnsNull()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((SupportTicket?)null);

        var result = await _sut.GetTicketAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    // --- GetTicketByNumberAsync ---

    [Fact]
    public async Task GetTicketByNumberAsync_TicketExists_ReturnsCorrectTicketNumber()
    {
        _repositoryMock.Setup(r => r.GetByTicketNumberAsync(7)).ReturnsAsync(SampleTicket(ticketNumber: 7));

        var result = await _sut.GetTicketByNumberAsync(7);

        result.Should().NotBeNull();
        result!.TicketNumber.Should().Be(7);
    }

    [Fact]
    public async Task GetTicketByNumberAsync_TicketNotFound_ReturnsNull()
    {
        _repositoryMock.Setup(r => r.GetByTicketNumberAsync(It.IsAny<int>())).ReturnsAsync((SupportTicket?)null);

        var result = await _sut.GetTicketByNumberAsync(999);

        result.Should().BeNull();
    }

    // --- GetTicketsByEmailAsync ---

    [Fact]
    public async Task GetTicketsByEmailAsync_TicketsExist_ReturnsAllForEmail()
    {
        var email = "user@example.com";
        var tickets = new List<SupportTicket> { SampleTicket(ticketNumber: 1), SampleTicket(ticketNumber: 2) };
        _repositoryMock.Setup(r => r.GetByEmailAsync(email)).ReturnsAsync(tickets);

        var result = await _sut.GetTicketsByEmailAsync(email);

        result.Should().HaveCount(2);
        result.Should().OnlyContain(t => t.UserEmail == email);
    }

    [Fact]
    public async Task GetTicketsByEmailAsync_NoTickets_ReturnsEmpty()
    {
        _repositoryMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync(new List<SupportTicket>());

        var result = await _sut.GetTicketsByEmailAsync("nobody@example.com");

        result.Should().BeEmpty();
    }
}
