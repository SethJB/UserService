using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using UserService.Core.DTOs;
using UserService.Tests.Integration.Infrastructure;

namespace UserService.Tests.Integration.Controllers.Commands;

public class UserProfileCommandControllerIntegrationTests : IClassFixture<IntegrationTestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public UserProfileCommandControllerIntegrationTests(IntegrationTestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<UserResponseDto> CreateUserAsync(string suffix)
    {
        var dto = new UserDto
        {
            Username = $"cmdprofile{suffix}",
            Email = $"cmdprofile{suffix}@example.com",
            Password = "P@ssword123",
            FirstName = "Cmd",
            LastName = "User"
        };
        var response = await _client.PostAsJsonAsync("/v1/users/register", dto);
        return (await response.Content.ReadFromJsonAsync<UserResponseDto>())!;
    }

    private static MultipartFormDataContent BuildCreateForm(Guid userId, string displayName, string? bio = null)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(userId.ToString()), "UserId");
        form.Add(new StringContent(displayName), "DisplayName");
        if (bio is not null)
            form.Add(new StringContent(bio), "Bio");
        return form;
    }

    private static MultipartFormDataContent BuildProfileForm(Guid? userId = null, string? displayName = null, string? bio = null)
    {
        var form = new MultipartFormDataContent();
        if (userId is not null)
            form.Add(new StringContent(userId.ToString()!), "UserId");
        if (displayName is not null)
            form.Add(new StringContent(displayName), "DisplayName");
        if (bio is not null)
            form.Add(new StringContent(bio), "Bio");
        return form;
    }

    // --- POST /v1/userprofile ---

    [Fact]
    public async Task CreateUserProfile_ValidRequest_Returns201WithLocationHeader()
    {
        var user = await CreateUserAsync("_c_cp1");

        var response = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Test Display", "A short bio."));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.Id.Should().NotBeEmpty();
        body.UserId.Should().Be(user.Id);
        body.DisplayName.Should().Be("Test Display");
        body.Bio.Should().Be("A short bio.");
    }

    [Fact]
    public async Task CreateUserProfile_LocationHeaderPointsToGetEndpoint()
    {
        var user = await CreateUserAsync("_c_loc1");

        var createResponse = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Test Display"));
        var created = await createResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        var getResponse = await _client.GetAsync(createResponse.Headers.Location);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        fetched!.Id.Should().Be(created!.Id);
    }

    [Fact]
    public async Task CreateUserProfile_UserDoesNotExist_Returns404()
    {
        var response = await _client.PostAsync("/v1/userprofile", BuildCreateForm(Guid.NewGuid(), "Test Display"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateUserProfile_DuplicateUserId_Returns409()
    {
        var user = await CreateUserAsync("_c_dup1");
        await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "First"));

        var response = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Second"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateUserProfile_EmptyDisplayName_Returns400()
    {
        var user = await CreateUserAsync("_c_val1");

        var response = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, ""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateUserProfile_OptionalFieldsOmitted_Returns201WithNullFields()
    {
        var user = await CreateUserAsync("_c_opt1");

        var response = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Minimal"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.Avatar.Should().BeNull();
        body.Bio.Should().BeNull();
    }

    // --- PUT /v1/userprofile/{id} ---

    [Fact]
    public async Task UpdateUserProfile_ValidRequest_Returns200WithUpdatedFields()
    {
        var user = await CreateUserAsync("_c_upd1");
        var createResponse = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Original"));
        var created = await createResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        var response = await _client.PutAsync($"/v1/userprofile/{created!.Id}", BuildProfileForm(displayName: "Updated Name", bio: "New bio."));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.DisplayName.Should().Be("Updated Name");
        body.Bio.Should().Be("New bio.");
    }

    [Fact]
    public async Task UpdateUserProfile_NonExistentProfile_Returns404()
    {
        var response = await _client.PutAsync($"/v1/userprofile/{Guid.NewGuid()}", BuildProfileForm(displayName: "X"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateUserProfile_OnlyUpdatesProvidedFields()
    {
        var user = await CreateUserAsync("_c_upd2");
        var createResponse = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Original", "Original bio."));
        var created = await createResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        var response = await _client.PutAsync($"/v1/userprofile/{created!.Id}", BuildProfileForm(displayName: "Changed"));
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        body!.Avatar.Should().Be(created.Avatar);
        body.Bio.Should().Be(created.Bio);
    }

    [Fact]
    public async Task UpdateUserProfile_UpdatedAtIsRefreshed()
    {
        var user = await CreateUserAsync("_c_upd3");
        var createResponse = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Original"));
        var created = await createResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        var response = await _client.PutAsync($"/v1/userprofile/{created!.Id}", BuildProfileForm(displayName: "Changed"));
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        body!.UpdatedAt.Should().BeOnOrAfter(created.UpdatedAt);
    }

    // --- Location ---

    [Fact]
    public async Task CreateUserProfile_WithLocation_Returns201WithLocationFields()
    {
        var user = await CreateUserAsync("_c_wloc1");

        var form = new MultipartFormDataContent();
        form.Add(new StringContent(user.Id.ToString()), "UserId");
        form.Add(new StringContent("Located User"), "DisplayName");
        form.Add(new StringContent("123 Main St"), "Location.AddressLine1");
        form.Add(new StringContent("Apt 4B"), "Location.AddressLine2");
        form.Add(new StringContent("Springfield"), "Location.City");
        form.Add(new StringContent("IL"), "Location.State");
        form.Add(new StringContent("62701"), "Location.ZipCode");

        var response = await _client.PostAsync("/v1/userprofile", form);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.Location.Should().NotBeNull();
        body.Location!.AddressLine1.Should().Be("123 Main St");
        body.Location.AddressLine2.Should().Be("Apt 4B");
        body.Location.City.Should().Be("Springfield");
        body.Location.State.Should().Be("IL");
        body.Location.ZipCode.Should().Be("62701");
    }

    [Fact]
    public async Task CreateUserProfile_WithoutLocation_LocationIsNull()
    {
        var user = await CreateUserAsync("_c_noloc1");
        var response = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "No Location"));

        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.Location.Should().BeNull();
    }

    [Fact]
    public async Task UpdateUserProfile_WithLocation_PersistsLocation()
    {
        var user = await CreateUserAsync("_c_uloc1");
        var createResponse = await _client.PostAsync("/v1/userprofile", BuildCreateForm(user.Id, "Original"));
        var created = await createResponse.Content.ReadFromJsonAsync<UserProfileResponseDto>();

        var form = new MultipartFormDataContent();
        form.Add(new StringContent("789 Oak Ave"), "Location.AddressLine1");
        form.Add(new StringContent("Shelbyville"), "Location.City");
        form.Add(new StringContent("IL"), "Location.State");
        form.Add(new StringContent("62565"), "Location.ZipCode");

        var response = await _client.PutAsync($"/v1/userprofile/{created!.Id}", form);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserProfileResponseDto>();
        body!.Location.Should().NotBeNull();
        body.Location!.AddressLine1.Should().Be("789 Oak Ave");
        body.Location.City.Should().Be("Shelbyville");
        body.Location.State.Should().Be("IL");
        body.Location.ZipCode.Should().Be("62565");
    }
}
