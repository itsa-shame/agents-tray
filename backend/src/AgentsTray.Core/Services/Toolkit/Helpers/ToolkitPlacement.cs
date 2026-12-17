using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Toolkit.Models;

namespace AgentsTray.Core.Services.Toolkit.Helpers;

/// <summary>
///     Whether an entry would run on a machine's OS (docs/shared-toolkit/PLAN.md, K6). Only an MCP server started as a
///     program is checked: one named by a Windows path, a Windows program type or Windows' shells does not run on
///     Linux or macOS, and one named by an absolute POSIX path does not run on Windows. Skills are copied as they are.
/// </summary>
public static class ToolkitPlacement
{
    private static readonly string[] WindowsExtensions = [".exe", ".cmd", ".bat", ".ps1"];
    private static readonly string[] WindowsShells = ["cmd", "powershell"];

    /// <summary>Null when the entry would run there.</summary>
    public static NotHereReason? Check(PortableItem item, HostOs os)
    {
        if (item is not PortableServer { Kind: PortableServerKind.Stdio } server) return null;

        var command = server.Command.Trim();
        var foreign = os == HostOs.Windows ? IsPosixPath(command) : IsWindowsOnly(command);
        return foreign ? NotHereReason.OtherOs : null;
    }

    private static bool IsWindowsOnly(string command)
    {
        var drive = command.Length > 2 && char.IsAsciiLetter(command[0]) && command[1] == ':' && command[2] is '\\' or '/';
        var name = command.Split('\\', '/')[^1];
        var stem = Path.GetFileNameWithoutExtension(name);
        return drive || command.StartsWith(@"\\", StringComparison.Ordinal) ||
               WindowsExtensions.Any(extension => name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) ||
               WindowsShells.Any(shell => string.Equals(stem, shell, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsPosixPath(string command)
    {
        return command.StartsWith('/') || command.StartsWith("~/", StringComparison.Ordinal);
    }
}
