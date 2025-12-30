using AliExpressSdk.ConsoleHarness.Services;

namespace AliExpressSdk.ConsoleHarness.Commands;

/// <summary>
/// Handles the authorization command flow.
/// </summary>
public class AuthorizeCommand
{
    private readonly AuthorizationUrlBuilder _urlBuilder;
    private readonly ConsolePrompt _prompt;
    private readonly AuthenticationHandler _authHandler;

    public AuthorizeCommand(
        AuthorizationUrlBuilder urlBuilder,
        ConsolePrompt prompt,
        AuthenticationHandler authHandler)
    {
        _urlBuilder = urlBuilder;
        _prompt = prompt;
        _authHandler = authHandler;
    }

    public async Task<int> ExecuteAsync()
    {
        var authUrl = _urlBuilder.BuildUrl();
        var authCode = _prompt.PromptForAuthCode(authUrl);
        
        Console.WriteLine();
        Console.WriteLine("Creating access token...");
        
        var token = await _authHandler.CreateToken(authCode);
        
        if (token != null)
        {
            Console.WriteLine("Authorization successful!");
            Console.WriteLine($"Access token: {token.AccessToken}");
            return 0;
        }
        
        Console.Error.WriteLine("Authorization failed.");
        return 1;
    }
}
