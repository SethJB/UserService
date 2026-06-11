using FluentAssertions;
using UserService.Core.DTOs;
using UserService.Core.Email;

namespace UserService.Tests.Unit.Email;

public class SupportTicketEmailTemplateTests
{
    private static SupportTicketResponseDto SampleTicket() => new()
    {
        Id = Guid.NewGuid(),
        TicketNumber = 42,
        Subject = "Login issue",
        Description = "I cannot log in after the update.",
        UserEmail = "jane@example.com",
        UserFirstName = "Jane",
        UserLastName = "Doe",
        CreatedAt = new DateTime(2025, 6, 15, 10, 30, 0, DateTimeKind.Utc)
    };

    // --- BuildSubject ---

    [Fact]
    public void BuildSubject_PrefixesWithATTENTION()
    {
        var subject = SupportTicketEmailTemplate.BuildSubject("Login issue");

        subject.Should().Be("ATTENTION: Login issue");
    }

    [Fact]
    public void BuildSubject_IncludesFullTicketSubject()
    {
        var ticketSubject = "Password reset needed for account";

        var subject = SupportTicketEmailTemplate.BuildSubject(ticketSubject);

        subject.Should().StartWith("ATTENTION: ");
        subject.Should().Contain(ticketSubject);
    }

    // --- BuildBody ---

    [Fact]
    public void BuildBody_ContainsUserFirstAndLastName()
    {
        var ticket = SampleTicket();

        var body = SupportTicketEmailTemplate.BuildBody(ticket);

        body.Should().Contain("Jane");
        body.Should().Contain("Doe");
    }

    [Fact]
    public void BuildBody_ContainsUserEmail()
    {
        var ticket = SampleTicket();

        var body = SupportTicketEmailTemplate.BuildBody(ticket);

        body.Should().Contain("jane@example.com");
    }

    [Fact]
    public void BuildBody_ContainsDescription()
    {
        var ticket = SampleTicket();

        var body = SupportTicketEmailTemplate.BuildBody(ticket);

        body.Should().Contain("I cannot log in after the update.");
    }

    [Fact]
    public void BuildBody_ContainsTicketSubject()
    {
        var ticket = SampleTicket();

        var body = SupportTicketEmailTemplate.BuildBody(ticket);

        body.Should().Contain("Login issue");
    }

    [Fact]
    public void BuildBody_ContainsTicketNumber()
    {
        var ticket = SampleTicket();

        var body = SupportTicketEmailTemplate.BuildBody(ticket);

        body.Should().Contain("42");
    }

    [Fact]
    public void BuildBody_IsValidHtml()
    {
        var ticket = SampleTicket();

        var body = SupportTicketEmailTemplate.BuildBody(ticket);

        body.Should().Contain("<!DOCTYPE html>");
        body.Should().Contain("<html");
        body.Should().Contain("</html>");
    }
}
