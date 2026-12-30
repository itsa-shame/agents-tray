using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays Google Chrome (<c>chrome.exe</c>, first on the sandbox's PATH): records the command line the app gives it
///     (<c>--profile-directory=&lt;folder&gt; [url]</c>) in the hub's <c>browser</c> sink and, as Chrome does for a folder
///     it does not know, adds the profile to <c>Local State</c> under the sandbox's user data folder; then returns. No
///     window opens and nothing is fetched.
/// </summary>
public sealed class BrowserEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "chrome";

    private const string ProfileFlag = "--profile-directory=";

    private readonly ILogger _logger = context.Logs.CreateLogger<BrowserEmulator>();

    public async Task<int> RunAsync()
    {
        var folder = context.Args.FirstOrDefault(arg => arg.StartsWith(ProfileFlag, StringComparison.Ordinal))?[ProfileFlag.Length..];
        try
        {
            await context.Hub.SinkAsync("browser", new JsonObject
            {
                ["program"] = Name,
                ["args"] = Arguments.ToJson(context.Args),
                ["profile"] = folder
            });
        }
        catch (HttpRequestException error)
        {
            _logger.LogError("chrome (emulated): the hub did not take the record: {Reason}", error.Message);
        }

        if (folder is { Length: > 0 }) AddProfile(folder);
        return 0;
    }

    /// <summary>The profile in <c>Local State</c> (made when missing), named after its folder, as a new profile is.</summary>
    private void AddProfile(string folder)
    {
        var localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        if (string.IsNullOrEmpty(localAppData)) return;

        var userData = Path.Combine(localAppData, "Google", "Chrome", "User Data");
        var file = Path.Combine(userData, "Local State");
        try
        {
            Directory.CreateDirectory(Path.Combine(userData, folder));
            var state = File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? [] : [];
            var profile = state["profile"] as JsonObject ?? new JsonObject();
            var cache = profile["info_cache"] as JsonObject ?? new JsonObject();
            if (!cache.ContainsKey(folder)) cache[folder] = new JsonObject { ["name"] = folder };
            profile["info_cache"] = cache;
            state["profile"] = profile;
            File.WriteAllText(file, state.ToJsonString());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogError("chrome (emulated): could not add the profile {Folder}: {Reason}", folder, error.Message);
        }
    }
}
