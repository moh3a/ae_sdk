using Microsoft.Extensions.Options;
using AliExpressSdk.ConsoleHarness.Configuration;

namespace AliExpressSdk.ConsoleHarness.Services;

/// <summary>
/// Generates authorization URLs for the OAuth flow.
/// </summary>
public class AuthorizationUrlBuilder
{
    private readonly AliExpressOptions _options;

    public AuthorizationUrlBuilder(IOptions<AliExpressOptions> options)
    {
        _options = options.Value;
    }

    public string BuildUrl(string? redirectUri = null)
    {
        var uri = $"{_options.AuthorizationUrl}?client_id={_options.AppKey}&site=aliexpress&redirect_uri={Uri.EscapeDataString(redirectUri ?? "https://localhost")}";
        return uri;
    }
}
