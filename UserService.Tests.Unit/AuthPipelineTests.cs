using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UserService.API;
using UserService.Core.DTOs;
using UserService.Core.Interfaces;

namespace UserService.Tests.Unit;

/// <summary>The real request pipeline with the database swapped out.</summary>
public class AuthPipelineTests : IDisposable
{
    private readonly UserResponseDto _me = new() { Id = Guid.NewGuid(), Email = "me@example.com" };
    private readonly Mock<IUserService> _users = new();
    private readonly WebApplicationFactory<Program> _app;

    public AuthPipelineTests()
    {
        _users.Setup(u => u.SignInAsync(It.IsAny<SignInDto>())).ReturnsAsync(_me);
        _users.Setup(u => u.GetUserAsync(_me.Id)).ReturnsAsync(_me);

        var folder = Path.Combine(Path.GetTempPath(), "pantry-tests-" + Guid.NewGuid().ToString("N"));
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("environment", "Development");
            host.UseSetting("Auth:PrivateKeyPath", Path.Combine(folder, "private.pem"));
            host.UseSetting("Auth:PublicKeyPath", Path.Combine(folder, "public.pem"));
            host.ConfigureTestServices(services => services.AddScoped(_ => _users.Object));
        });
    }

    public void Dispose() => _app.Dispose();

    private static HttpRequestMessage SignInRequest(bool withHeader)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/v1/users/signin")
        {
            Content = JsonContent.Create(new { identifier = "me@example.com", password = "secret-for-tests" }),
        };
        if (withHeader) request.Headers.Add("X-Requested-With", "pantry");
        return request;
    }

    [Fact]
    public async Task Me_without_a_token_is_401() =>
        (await _app.CreateClient().GetAsync("/v1/users/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Sign_in_cookie_then_opens_me_and_only_my_account()
    {
        var client = _app.CreateClient();
        (await client.SendAsync(SignInRequest(withHeader: true))).StatusCode.Should().Be(HttpStatusCode.OK);

        (await client.GetAsync("/v1/users/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync($"/v1/users/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_write_without_the_header_is_refused() =>
        (await _app.CreateClient().SendAsync(SignInRequest(withHeader: false))).StatusCode
            .Should().Be(HttpStatusCode.Forbidden);

    [Fact]
    public async Task A_token_signed_with_another_key_is_401()
    {
        var client = _app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", TestAuth.Issuer().Create(_me.Id));

        (await client.GetAsync("/v1/users/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_bearer_token_from_this_service_works()
    {
        var client = _app.CreateClient();
        var token = _app.Services.GetRequiredService<TokenIssuer>().Create(_me.Id);
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        (await client.GetAsync("/v1/users/me")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>A new endpoint is locked unless it is added here on purpose.</summary>
    [Fact]
    public void Only_these_endpoints_are_open()
    {
        var open = _app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText);

        open.Should().BeEquivalentTo(["v1/users/signin", "v1/users/signout", "v1/users/register"]);
    }
}
