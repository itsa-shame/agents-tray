using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Installations.Scan;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

/// <summary>
///     The user's environment variables as one JSON object in a file (<c>{"NAME": "value"}</c>): a test sandbox's stand-in
///     for the registry and the shell profiles (<see cref="Platform.Machine.UserEnvironmentFile" />). A missing or broken
///     file holds no variables.
/// </summary>
public sealed class FileUserEnvironment(string path) : IUserEnvironment
{
    public string Where => path;

    public string? Get(string name)
    {
        return Read().GetValueOrDefault(name);
    }

    public void Set(string name, string? value)
    {
        var variables = new Dictionary<string, string>(Read(), StringComparer.Ordinal);
        if (value is null)
            variables.Remove(name);
        else
            variables[name] = value;

        SharedFile.WriteAllTextAtomic(path, JsonSerializer.Serialize(variables));
    }

    private IReadOnlyDictionary<string, string> Read()
    {
        var text = VersionFiles.TryRead(path);
        if (string.IsNullOrWhiteSpace(text)) return new Dictionary<string, string>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(text) ?? new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }
}
