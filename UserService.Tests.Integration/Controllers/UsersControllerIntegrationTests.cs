using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using UserService.Core.DTOs;
using UserService.Tests.Integration.Infrastructure;

namespace UserService.Tests.Integration.Controllers;

public class UsersControllerIntegrationTests : IClassFixture<IntegrationTestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public UsersControllerIntegrationTests(IntegrationTestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static UserDto ValidCreateDto(string suffix = "") => new()
    {
        Username = $"testuser{suffix}",
        Identifier = $"test{suffix}@example.com",
        Email = $"test{suffix}@example.com",
        Password = "P@ssword123",
        FirstName = "Test",
        LastName = "User"
    };

    // --- POST /v1/users/signin ---

    [Fact]
    public async Task SignIn_ValidEmail_Returns200WithUserInfo()
    {
        var dto = ValidCreateDto("_signin1");
        await _client.PostAsJsonAsync("/v1/users/register", dto);

        var response = await _client.PostAsJsonAsync("/v1/users/signin",
            new SignInDto { Identifier = dto.Email!, Password = dto.Password! });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        body!.Username.Should().Be(dto.Username);
        body.Email.Should().Be(dto.Email);
        body.FirstName.Should().Be(dto.FirstName);
        body.LastName.Should().Be(dto.LastName);
        body.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task SignIn_WrongPassword_Returns401()
    {
        var dto = ValidCreateDto("_signin2");
        await _client.PostAsJsonAsync("/v1/users/register", dto);

        var response = await _client.PostAsJsonAsync("/v1/users/signin",
            new SignInDto { Identifier = dto.Email!, Password = "WrongPass!" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SignIn_UnknownEmail_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/v1/users/signin",
            new SignInDto { Identifier = "ghost@example.com", Password = "any" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SignIn_MissingFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/v1/users/signin", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- POST /api/users/register ---

    [Fact]
    public async Task CreateUser_ValidRequest_Returns201WithUser()
    {
        var dto = ValidCreateDto("_create1");
        var response = await _client.PostAsJsonAsync("/v1/users/register",dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        body.Should().NotBeNull();
        body!.Username.Should().Be(dto.Username);
        body.Email.Should().Be(dto.Email);
        body.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateUser_DuplicateUsername_Returns409()
    {
        var dto = ValidCreateDto("_dup_user");
        await _client.PostAsJsonAsync("/v1/users/register",dto);

        var dto2 = new UserDto { Username = dto.Username, Identifier = "different@example.com", Password = dto.Password, FirstName = dto.FirstName, LastName = dto.LastName };
        var response = await _client.PostAsJsonAsync("/v1/users/register",dto2);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_Returns409()
    {
        var dto = ValidCreateDto("_dup_email");
        await _client.PostAsJsonAsync("/v1/users/register",dto);

        var dto2 = new UserDto { Username = "differentuser", Identifier = dto.Email, Password = dto.Password, FirstName = dto.FirstName, LastName = dto.LastName };
        var response = await _client.PostAsJsonAsync("/v1/users/register",dto2);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateUser_InvalidEmail_Returns400()
    {
        var base_dto = ValidCreateDto("_bad");
        var dto = new UserDto { Username = base_dto.Username, Identifier = "not-an-email", Password = base_dto.Password, FirstName = base_dto.FirstName, LastName = base_dto.LastName };
        var response = await _client.PostAsJsonAsync("/v1/users/register",dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- GET /api/users/{id} ---

    [Fact]
    public async Task GetUser_ExistingUser_Returns200()
    {
        var dto = ValidCreateDto("_get1");
        var createResponse = await _client.PostAsJsonAsync("/v1/users/register",dto);
        var created = await createResponse.Content.ReadFromJsonAsync<UserResponseDto>();

        var response = await _client.GetAsync($"/v1/users/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        body!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetUser_NonExistentUser_Returns404()
    {
        var response = await _client.GetAsync($"/v1/users/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- PUT /api/users/{id} ---

    [Fact]
    public async Task UpdateUser_ValidRequest_Returns200WithUpdatedData()
    {
        var dto = ValidCreateDto("_upd1");
        var createResponse = await _client.PostAsJsonAsync("/v1/users/register",dto);
        var created = await createResponse.Content.ReadFromJsonAsync<UserResponseDto>();

        var updateDto = new UserDto { FirstName = "Updated", LastName = "Name" };
        var response = await _client.PutAsJsonAsync($"/v1/users/{created!.Id}", updateDto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UserResponseDto>();
        body!.FirstName.Should().Be("Updated");
        body.LastName.Should().Be("Name");
    }

    [Fact]
    public async Task UpdateUser_NonExistentUser_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"/v1/users/{Guid.NewGuid()}", new UserDto { FirstName = "X" });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateUser_DuplicateEmail_Returns409()
    {
        var user1 = ValidCreateDto("_upd_email1");
        var user2 = ValidCreateDto("_upd_email2");
        await _client.PostAsJsonAsync("/v1/users/register",user1);
        var create2 = await _client.PostAsJsonAsync("/v1/users/register",user2);
        var created2 = await create2.Content.ReadFromJsonAsync<UserResponseDto>();

        var updateDto = new UserDto { Email = user1.Email };
        var response = await _client.PutAsJsonAsync($"/v1/users/{created2!.Id}", updateDto);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    // --- PUT /api/users/{id}/password ---

    [Fact]
    public async Task ChangePassword_ValidCurrentPassword_Returns204()
    {
        var dto = ValidCreateDto("_pwd1");
        var createResponse = await _client.PostAsJsonAsync("/v1/users/register",dto);
        var created = await createResponse.Content.ReadFromJsonAsync<UserResponseDto>();

        var changeDto = new ChangePasswordDto { CurrentPassword = dto.Password!, NewPassword = "NewP@ss456" };
        var response = await _client.PutAsJsonAsync($"/v1/users/{created!.Id}/password", changeDto);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Returns401()
    {
        var dto = ValidCreateDto("_pwd2");
        var createResponse = await _client.PostAsJsonAsync("/v1/users/register",dto);
        var created = await createResponse.Content.ReadFromJsonAsync<UserResponseDto>();

        var changeDto = new ChangePasswordDto { CurrentPassword = "WrongPassword!", NewPassword = "NewP@ss456" };
        var response = await _client.PutAsJsonAsync($"/v1/users/{created!.Id}/password", changeDto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangePassword_NonExistentUser_Returns404()
    {
        var changeDto = new ChangePasswordDto { CurrentPassword = "any", NewPassword = "NewP@ss456" };
        var response = await _client.PutAsJsonAsync($"/v1/users/{Guid.NewGuid()}/password", changeDto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangePassword_NewPasswordHashedCorrectly_AllowsLoginWithNewPassword()
    {
        var dto = ValidCreateDto("_pwd3");
        var createResponse = await _client.PostAsJsonAsync("/v1/users/register",dto);
        var created = await createResponse.Content.ReadFromJsonAsync<UserResponseDto>();

        // Change password
        var changeDto = new ChangePasswordDto { CurrentPassword = dto.Password!, NewPassword = "BrandNew@789" };
        await _client.PutAsJsonAsync($"/v1/users/{created!.Id}/password", changeDto);

        // Verify old password no longer works
        var oldPwdDto = new ChangePasswordDto { CurrentPassword = dto.Password!, NewPassword = "AnotherPass@1" };
        var response = await _client.PutAsJsonAsync($"/v1/users/{created.Id}/password", oldPwdDto);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Verify new password works
        var newPwdDto = new ChangePasswordDto { CurrentPassword = "BrandNew@789", NewPassword = "FinalPass@99" };
        var response2 = await _client.PutAsJsonAsync($"/v1/users/{created.Id}/password", newPwdDto);
        response2.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
