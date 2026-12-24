using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using UserService.API;

namespace UserService.Tests.Unit;

public static class TestAuth
{
    /// <summary>Runs the controller as the given user, the way a validated token would.</summary>
    public static T SignedInAs<T>(this T controller, Guid userId) where T : ControllerBase
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())], "test")),
            },
        };
        return controller;
    }

    /// <summary>A token issuer with a throwaway key kept in a temporary folder.</summary>
    public static TokenIssuer Issuer()
    {
        var folder = Path.Combine(Path.GetTempPath(), "pantry-tests-" + Guid.NewGuid().ToString("N"));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:PrivateKeyPath"] = Path.Combine(folder, "private.pem"),
            ["Auth:PublicKeyPath"] = Path.Combine(folder, "public.pem"),
        }).Build();
        return new TokenIssuer(config, Mock.Of<IHostEnvironment>(e => e.EnvironmentName == "Development"));
    }
}
