using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Freeze;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Storage;

/// <summary>
///     The user's environment variables as the sandbox keeps them (the file <c>userEnvironment</c> names in the sandbox
///     file, read and written as the app does: <see cref="FileUserEnvironment" />), where a stand-in writes what the real
///     tool writes into HKCU\Environment or a shell profile (WinGet's PATH entries).
/// </summary>
public sealed class SandboxUserEnvironment(FileUserEnvironment variables)
{
    private const string PathVariable = "Path";

    /// <summary>The environment of the sandbox AGENTS_TOOLKIT_SANDBOX names; null outside one or when it keeps none.</summary>
    public static SandboxUserEnvironment? Open(ILogger logger)
    {
        var sandboxFile = Environment.GetEnvironmentVariable(Machine.SandboxVariable);
        if (string.IsNullOrEmpty(sandboxFile) || !File.Exists(sandboxFile)) return null;

        try
        {
            return SandboxFile.Load(sandboxFile).UserEnvironmentFile is { } file
                ? new SandboxUserEnvironment(new FileUserEnvironment(file))
                : null;
        }
        catch (InvalidDataException error)
        {
            logger.LogDebug(error, "The sandbox file {File} cannot be read; the user's Path stays as it is", sandboxFile);
            return null;
        }
    }

    /// <summary>Appends <paramref name="folder" /> to the user's <c>Path</c>; false when it is there already.</summary>
    public bool AddToPath(string folder)
    {
        var entries = (variables.Get(PathVariable) ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries);
        if (entries.Contains(folder, StringComparer.OrdinalIgnoreCase)) return false;

        variables.Set(PathVariable, string.Join(';', entries.Append(folder)));
        return true;
    }
}
