using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using UserService.Core.DTOs;
using UserService.Tests.Integration.Infrastructure;

namespace UserService.Tests.Integration.Controllers.Queries;

public class UserProfileQueryControllerIntegrationTests : IClassFixture<IntegrationTestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public UserProfileQueryControllerIntegrationTests(IntegrationTestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<UserProfileResponseDto> CreateUserProfileAsync(string suffix)
    {
        var userDto = new UserDto
        {
            Username = $"qryprofile{suffix}",
            Email = $"qryprofile{suffix}@example.com",
            Password = "P@ssword123",
            FirstName = "Query",
            LastName = "User"
        };
        var userResponse = await _client.PostAsJsonAsync("/v1/users/register", userDto);
        var user = (await userResponse.Content.ReadFromJsonAsync<UserResponseDto>())!;

        var form = new MultipartFormDataContent();
        form.Add(new StringContent(user.Id.ToString()), "UserId");
        form.Add(new StringContent($"Display {suffix}"), "DisplayName");
        form.Add(new StringContent("Integration test bio."), "Bio");

        var profileResponse = await _client.PostAsync("/v1/userprofile", form);
        return (await profileResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>())!;
    }

    // --- GET /v1/userprofile/{id} ---

    [Fact]
    public async Task GetUserProfile_ExistingProfile_Returns200WithCorrectBody()
    {
        var created = await CreateUserProfileAsync("_q_get1");

        var response = await _client.GetAsync($"/v1/userprofile/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.Id.Should().Be(created.Id);
        body.UserId.Should().Be(created.UserId);
        body.DisplayName.Should().Be(created.DisplayName);
        body.Avatar.Should().Be(created.Avatar);
        body.Bio.Should().Be(created.Bio);
    }

    [Fact]
    public async Task GetUserProfile_NonExistentId_Returns404()
    {
        var response = await _client.GetAsync($"/v1/userprofile/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetUserProfile_InvalidGuid_Returns404()
    {
        var response = await _client.GetAsync("/v1/userprofile/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- GET /v1/userprofile/user/{userId} ---

    [Fact]
    public async Task GetUserProfileByUserId_ExistingProfile_Returns200WithCorrectBody()
    {
        var created = await CreateUserProfileAsync("_q_gpu1");

        var response = await _client.GetAsync($"/v1/userprofile/user/{created.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.UserId.Should().Be(created.UserId);
        body.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetUserProfileByUserId_UserWithNoProfile_Returns404()
    {
        var response = await _client.GetAsync($"/v1/userprofile/user/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetUserProfileByUserId_InvalidGuid_Returns404()
    {
        var response = await _client.GetAsync("/v1/userprofile/user/not-a-guid");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
