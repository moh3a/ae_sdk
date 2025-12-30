using Microsoft.Extensions.Options;
using AliExpressSdk.Clients;
using AliExpressSdk.ConsoleHarness.Configuration;
using AliExpressSdk.Models;
using AliExpressSdk.Services;

namespace AliExpressSdk.ConsoleHarness.Services;

/// <summary>
/// Handles authentication flow for obtaining and refreshing tokens.
/// </summary>
public class AuthenticationHandler
{
    private readonly AliExpressOptions _options;
    private readonly SignatureService _signatureService;
    private readonly ApiCallPersistence _persistence;

    public AuthenticationHandler(
        IOptions<AliExpressOptions> options,
        SignatureService signatureService,
        ApiCallPersistence persistence)
    {
        _options = options.Value;
        _signatureService = signatureService;
        _persistence = persistence;
    }

    public async Task<TokenResponse?> CreateToken(string authCode)
    {
        const string apiPath = "/auth/token/create";
        
        var request = new TokenRequest
        {
            AppKey = _options.AppKey,
            Timestamp = TokenRequestBase.CreateTimestamp(),
            SignMethod = "sha256",
            Code = authCode,
            ApiPath = apiPath
        };

        var signature = _signatureService.Sign(apiPath, request.ToParameters());
        var signedRequest = new SignedTokenRequest
        {
            Request = request,
            Signature = signature
        };

        await _persistence.SaveRequest(apiPath, signedRequest.ToParameters());
        
        var client = new AESystemClient(_options.AppKey, _options.AppSecret, "");
        var result = await client.GenerateToken(request.ToParameters());

        if (result.Ok && result.Data is { } data)
        {
            await _persistence.SaveResponse(apiPath, data);
        }

        // TODO: Parse JsonElement response to TokenResponse model
        // For now, we save the raw response and return null
        // Future enhancement: deserialize data to TokenResponse
        return null;
    }
}
