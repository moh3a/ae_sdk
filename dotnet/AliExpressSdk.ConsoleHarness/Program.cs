using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AliExpressSdk.Clients;

if (args.Length == 0)
{
    PrintUsage();
    return;
}

var configuration = ReadConfiguration();
if (configuration == null)
{
    Console.Error.WriteLine("Required environment variables AE_APP_KEY, AE_APP_SECRET, or AE_SESSION are missing.");
    Console.Error.WriteLine("Set them before running the harness.");
    Environment.ExitCode = 1;
    return;
}

var (method, remainingArgs) = ParseMethod(args);
if (string.IsNullOrWhiteSpace(method))
{
    Console.Error.WriteLine("No API method supplied.");
    PrintUsage();
    Environment.ExitCode = 1;
    return;
}

var payloadFile = GetOptionValue("--payload", ref remainingArgs);
Dictionary<string, string> parameters;
try
{
    parameters = BuildParameters(remainingArgs, payloadFile);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Failed to read parameters: {ex.Message}");
    Environment.ExitCode = 1;
    return;
}

var client = new AEBaseClient(configuration.Value.AppKey, configuration.Value.AppSecret, configuration.Value.Session);
var result = await client.CallApiDirectly(method!, parameters);

if (result.Ok && result.Data is { } data)
{
    Console.WriteLine("Request succeeded.");
    Console.WriteLine(JsonSerializer.Serialize(data, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
}
else
{
    Console.Error.WriteLine("Request failed.");
    if (!string.IsNullOrWhiteSpace(result.Message))
    {
        Console.Error.WriteLine($"Message: {result.Message}");
    }

    if (result.ErrorResponse is { } error)
    {
        Console.Error.WriteLine("AliExpress error response:");
        Console.Error.WriteLine(JsonSerializer.Serialize(error, new JsonSerializerOptions
        {
            WriteIndented = true
        }));
    }
}

static (string? Method, string[] RemainingArgs) ParseMethod(string[] args)
{
    if (args.Length == 0)
    {
        return (null, Array.Empty<string>());
    }

    return (args[0], args.Skip(1).ToArray());
}

static string? GetOptionValue(string optionName, ref string[] args)
{
    var remaining = new List<string>();
    string? value = null;

    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == optionName)
        {
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"The option {optionName} requires a value.");
            }

            value = args[i + 1];
            i++; // Skip value
        }
        else
        {
            remaining.Add(args[i]);
        }
    }

    args = remaining.ToArray();
    return value;
}

static Dictionary<string, string> BuildParameters(IEnumerable<string> args, string? payloadFile)
{
    var parameters = new Dictionary<string, string>(StringComparer.Ordinal);

    if (!string.IsNullOrWhiteSpace(payloadFile))
    {
        if (!File.Exists(payloadFile))
        {
            throw new FileNotFoundException("Payload file not found.", payloadFile);
        }

        using var payloadStream = File.OpenRead(payloadFile);
        var payload = JsonSerializer.Deserialize<Dictionary<string, string>>(payloadStream);
        if (payload != null)
        {
            foreach (var kvp in payload)
            {
                parameters[kvp.Key] = kvp.Value;
            }
        }
    }

    foreach (var argument in args)
    {
        var separatorIndex = argument.IndexOf('=');
        if (separatorIndex < 1 || separatorIndex == argument.Length - 1)
        {
            throw new ArgumentException($"Could not parse parameter '{argument}'. Use the format key=value.");
        }

        var key = argument[..separatorIndex];
        var value = argument[(separatorIndex + 1)..];
        parameters[key] = value;
    }

    return parameters;
}

static (string AppKey, string AppSecret, string Session)? ReadConfiguration()
{
    var appKey = Environment.GetEnvironmentVariable("AE_APP_KEY");
    var appSecret = Environment.GetEnvironmentVariable("AE_APP_SECRET");
    var session = Environment.GetEnvironmentVariable("AE_SESSION");

    if (string.IsNullOrWhiteSpace(appKey) || string.IsNullOrWhiteSpace(appSecret) || string.IsNullOrWhiteSpace(session))
    {
        return null;
    }

    return (appKey, appSecret, session);
}

static void PrintUsage()
{
    Console.WriteLine("AliExpress SDK Console Harness");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --project dotnet/AliExpressSdk.ConsoleHarness <method> [key=value ...] [--payload payload.json]");
    Console.WriteLine();
    Console.WriteLine("Environment variables:");
    Console.WriteLine("  AE_APP_KEY     - Your AliExpress app key.");
    Console.WriteLine("  AE_APP_SECRET  - Your AliExpress app secret.");
    Console.WriteLine("  AE_SESSION     - Active session token.");
    Console.WriteLine();
    Console.WriteLine("Arguments:");
    Console.WriteLine("  method         - API method path (e.g. /auth/token/create or aliexpress.solution.something).");
    Console.WriteLine("  key=value      - Additional request parameters.");
    Console.WriteLine("  --payload      - Optional path to JSON file with additional parameters.");
}
