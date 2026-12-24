using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace UserService.API;

/// <summary>
/// Signs sign-in tokens. Only this service holds the private key; the others get the public one.
/// Key files default to ~/.config/pantry-planner and are made on first run in Development only.
/// </summary>
public class TokenIssuer
{
    public const string CookieName = "pp_auth";
    public const string Issuer = "pantry-planner-users";
    public const string Audience = "pantry-planner";
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private readonly RSA _rsa = RSA.Create(2048);

    public TokenIssuer(IConfiguration config, IHostEnvironment env)
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "pantry-planner");
        var privatePath = config["Auth:PrivateKeyPath"] ?? Path.Combine(folder, "jwt-private.pem");
        var publicPath = config["Auth:PublicKeyPath"] ?? Path.Combine(folder, "jwt-public.pem");

        if (config["Auth:PrivateKeyPem"] is { Length: > 0 } pem)
        {
            _rsa.ImportFromPem(pem);
            return;
        }

        if (File.Exists(privatePath))
        {
            _rsa.ImportFromPem(File.ReadAllText(privatePath));
        }
        else if (env.IsDevelopment())
        {
            WriteKeyFile(privatePath, _rsa.ExportPkcs8PrivateKeyPem());
        }
        else
        {
            throw new InvalidOperationException("No token signing key is configured (Auth:PrivateKeyPem or Auth:PrivateKeyPath).");
        }

        if (env.IsDevelopment())
            WriteKeyFile(publicPath, _rsa.ExportSubjectPublicKeyInfoPem());
    }

    public SecurityKey PublicKey => new RsaSecurityKey(_rsa.ExportParameters(false));

    public string Create(Guid userId) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer,
        Audience = Audience,
        Claims = new Dictionary<string, object> { ["sub"] = userId.ToString() },
        Expires = DateTime.UtcNow.Add(Lifetime),
        SigningCredentials = new SigningCredentials(new RsaSecurityKey(_rsa), SecurityAlgorithms.RsaSha256),
    });

    private static void WriteKeyFile(string path, string pem)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, pem);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}

public static class Auth
{
    public static IServiceCollection AddPantryAuth(this IServiceCollection services)
    {
        services.AddSingleton<TokenIssuer>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<TokenIssuer>((options, issuer) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = TokenIssuer.Issuer,
                    ValidAudience = TokenIssuer.Audience,
                    IssuerSigningKey = issuer.PublicKey,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (!context.Request.Headers.ContainsKey("Authorization"))
                            context.Token = context.Request.Cookies[TokenIssuer.CookieName];
                        return Task.CompletedTask;
                    },
                };
            });

        // Every endpoint needs sign-in unless it says [AllowAnonymous].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }

    /// <summary>
    /// Browsers attach the cookie by themselves, so writes made with it must also carry a header
    /// that another site cannot add.
    /// </summary>
    public static IApplicationBuilder UseCsrfHeader(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        var isRead = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method);
        if (!isRead
            && !request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            && request.Headers["X-Requested-With"] != "pantry")
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        await next(context);
    });

    public static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
}
