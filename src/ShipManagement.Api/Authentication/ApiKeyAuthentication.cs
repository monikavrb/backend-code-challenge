using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using ShipManagement.Api.ErrorHandling;

namespace ShipManagement.Api.Authentication;

public static class ApiKeyDefaults
{
    public const string Scheme = "ApiKey";
    public const string HeaderName = "X-Api-Key";

    /// <summary>The name of the authenticated identity: every key holder is the same client.</summary>
    public const string ClientName = "api-client";
}

public sealed class ApiKeySettings
{
    public const string SectionName = "Authentication";

    /// <summary>Supplied through user secrets or the Authentication__ApiKey environment variable.</summary>
    [Required]
    [MinLength(16)]
    public string? ApiKey { get; init; }
}

public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    IOptions<ApiKeySettings> settings)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var supplied) || supplied.Count != 1)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!Matches(supplied[0], settings.Value.ApiKey!))
        {
            return Task.FromResult(AuthenticateResult.Fail("The API key is not valid."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, ApiKeyDefaults.ClientName)], Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = ApiKeyDefaults.Scheme;

        await Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: ProblemTitles.Unauthorized,
                detail: $"A valid {ApiKeyDefaults.HeaderName} header is required.")
            .ExecuteAsync(Context);
    }

    // Hashing first gives equal-length inputs, so timing reveals neither the key nor its length.
    private static bool Matches(string? supplied, string expected) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(supplied ?? string.Empty)),
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}

public static class ApiKeyAuthenticationExtensions
{
    public static IServiceCollection AddApiKeyAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiKeySettings>()
            .Bind(configuration.GetSection(ApiKeySettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(ApiKeyDefaults.Scheme)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyDefaults.Scheme, null);

        return services;
    }
}
