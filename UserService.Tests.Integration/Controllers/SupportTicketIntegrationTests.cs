using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using UserService.Core.DTOs;
using UserService.Tests.Integration.Infrastructure;

namespace UserService.Tests.Integration.Controllers;

public class SupportTicketIntegrationTests : IClassFixture<IntegrationTestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public SupportTicketIntegrationTests(IntegrationTestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static CreateSupportTicketDto ValidDto(string subject = "Login issue") => new()
    {
        Subject = subject,
        Description = "I am unable to log into my account after the recent update.",
        UserEmail = "support@example.com",
        UserFirstName = "Jane",
        UserLastName = "Doe"
    };

    // --- POST /api/support-tickets ---

    [Fact]
    public async Task CreateTicket_ValidRequest_Returns201WithTicketNumber()
    {
        var response = await _client.PostAsJsonAsync("/v1/support-tickets", ValidDto());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<SupportTicketResponseDto>();
        body!.Id.Should().NotBeEmpty();
        body.TicketNumber.Should().BeGreaterThan(0);
        body.Subject.Should().Be("Login issue");
        body.UserEmail.Should().Be("support@example.com");
        body.UserFirstName.Should().Be("Jane");
        body.UserLastName.Should().Be("Doe");
        body.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task CreateTicket_TicketNumbersIncrement()
    {
        var first = await (await _client.PostAsJsonAsync("/v1/support-tickets", ValidDto("First"))).Content.ReadFromJsonAsync<SupportTicketResponseDto>();
        var second = await (await _client.PostAsJsonAsync("/v1/support-tickets", ValidDto("Second"))).Content.ReadFromJsonAsync<SupportTicketResponseDto>();

        second!.TicketNumber.Should().BeGreaterThan(first!.TicketNumber);
    }

    [Fact]
    public async Task CreateTicket_LocationHeaderPointsToGetEndpoint()
    {
        var createResponse = await _client.PostAsJsonAsync("/v1/support-tickets", ValidDto("Nav test"));
        var created = await createResponse.Content.ReadFromJsonAsync<SupportTicketResponseDto>();

        var getResponse = await _client.GetAsync(createResponse.Headers.Location);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<SupportTicketResponseDto>();
        fetched!.Id.Should().Be(created!.Id);
    }

    [Fact]
    public async Task CreateTicket_SubjectExceedsMaxLength_Returns400()
    {
        var dto = ValidDto(new string('A', 51));

        var response = await _client.PostAsJsonAsync("/v1/support-tickets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTicket_DescriptionExceedsMaxLength_Returns400()
    {
        var dto = ValidDto();
        dto.Description = new string('D', 1001);

        var response = await _client.PostAsJsonAsync("/v1/support-tickets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTicket_InvalidEmail_Returns400()
    {
        var dto = ValidDto();
        dto.UserEmail = "not-an-email";

        var response = await _client.PostAsJsonAsync("/v1/support-tickets", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateTicket_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/v1/support-tickets", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- GET /api/support-tickets/{id} ---

    [Fact]
    public async Task GetTicket_ExistingTicket_Returns200WithAllFields()
    {
        var created = await (await _client.PostAsJsonAsync("/v1/support-tickets", ValidDto("Get by ID"))).Content.ReadFromJsonAsync<SupportTicketResponseDto>();

        var response = await _client.GetAsync($"/v1/support-tickets/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SupportTicketResponseDto>();
        body!.Id.Should().Be(created.Id);
        body.TicketNumber.Should().Be(created.TicketNumber);
        body.Subject.Should().Be("Get by ID");
    }

    [Fact]
    public async Task GetTicket_NonExistentId_Returns404()
    {
        var response = await _client.GetAsync($"/v1/support-tickets/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- GET /api/support-tickets/number/{ticketNumber} ---

    [Fact]
    public async Task GetTicketByNumber_ExistingTicket_Returns200()
    {
        var created = await (await _client.PostAsJsonAsync("/v1/support-tickets", ValidDto("Number test"))).Content.ReadFromJsonAsync<SupportTicketResponseDto>();

        var response = await _client.GetAsync($"/v1/support-tickets/number/{created!.TicketNumber}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SupportTicketResponseDto>();
        body!.TicketNumber.Should().Be(created.TicketNumber);
    }

    [Fact]
    public async Task GetTicketByNumber_NonExistentNumber_Returns404()
    {
        var response = await _client.GetAsync("/v1/support-tickets/number/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- GET /api/support-tickets/user/{email} ---

    [Fact]
    public async Task GetTicketsByEmail_MultipleTickets_ReturnsAll()
    {
        var email = $"multi_{Guid.NewGuid():N}@example.com";
        var dto1 = ValidDto("Issue 1"); dto1.UserEmail = email;
        var dto2 = ValidDto("Issue 2"); dto2.UserEmail = email;
        await _client.PostAsJsonAsync("/v1/support-tickets", dto1);
        await _client.PostAsJsonAsync("/v1/support-tickets", dto2);

        var response = await _client.GetAsync($"/v1/support-tickets/user/{email}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<SupportTicketResponseDto>>();
        body!.Should().HaveCount(2);
        body.Should().OnlyContain(t => t.UserEmail == email);
    }

    [Fact]
    public async Task GetTicketsByEmail_NoTickets_ReturnsEmptyList()
    {
        var response = await _client.GetAsync($"/v1/support-tickets/user/nobody_{Guid.NewGuid():N}@example.com");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<SupportTicketResponseDto>>();
        body!.Should().BeEmpty();
    }
}
