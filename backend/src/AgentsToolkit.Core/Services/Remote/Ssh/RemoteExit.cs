using System.Globalization;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Services.Remote.Ssh;

/// <summary>
///     A reporting command's result (<see cref="RemoteCommand.Reporting" />): the exit code its last line of output
///     names, that line taken out of the output; a result without the line stays as ssh ended.
/// </summary>
public static class RemoteExit
{
    public static CommandResult Read(CommandResult result)
    {
        var output = result.Output.ReplaceLineEndings("\n").TrimEnd('\n');
        var start = output.LastIndexOf('\n') + 1;
        var last = output[start..];
        return last.StartsWith(RemoteCommand.ExitMarker, StringComparison.Ordinal) &&
               int.TryParse(last[RemoteCommand.ExitMarker.Length..], NumberStyles.None, CultureInfo.InvariantCulture,
                   out var code)
            ? result with { ExitCode = code, Output = start == 0 ? "" : output[..start] }
            : result;
    }
}
