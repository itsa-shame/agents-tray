using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.ServerSetup.Models;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     Tells which setup script the tray sent, by a line only that step's file holds (Sandbox.Tests composes every script
///     with Core's StepScripts and checks each is told apart, so a changed script shows there), and reads its preamble:
///     <c>#!/bin/sh</c>, then one <c>name='value'</c> line per parameter (POSIX quoting).
/// </summary>
public static class StepScripts
{
    private const string HelperArguments = "[ \"${1:-}\" = --job ] || set -- ";

    private static readonly (string Marker, StepKind Kind)[] Markers =
    [
        ("at_fact os-id", StepKind.Probe),
        ("uid=$(id -u)", StepKind.RootCheck),
        ("wrote the install record", StepKind.Prepare),
        ("at_job packages", StepKind.Packages),
        ("useradd -m -s /bin/bash", StepKind.ServiceUser),
        ("loginctl enable-linger", StepKind.Linger),
        ("visudo -cf", StepKind.InstallHelper),
        ("at_job \"agent-$command\"", StepKind.Agent)
    ];

    public static StepScript Read(string script)
    {
        var lines = script.Split('\n');
        var helper = lines.FirstOrDefault(line => line.StartsWith(HelperArguments, StringComparison.Ordinal));
        if (helper is not null)
            return new StepScript(StepKind.Helper, Preamble(lines), ShellWords.Split(helper[HelperArguments.Length..]));

        var kind = Markers.Where(marker => script.Contains(marker.Marker, StringComparison.Ordinal))
            .Select(marker => (StepKind?)marker.Kind).FirstOrDefault();
        return new StepScript(kind ?? StepKind.Unknown, Preamble(lines), []);
    }

    /// <summary>The <c>name='value'</c> lines after the first line, up to the first that is not one.</summary>
    private static Dictionary<string, string> Preamble(IEnumerable<string> lines)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines.Skip(1))
        {
            var equals = line.IndexOf('=');
            if (equals <= 0 || !line[..equals].All(c => char.IsAsciiLetterLower(c) || c == '_') || line.Length == equals + 1 ||
                line[equals + 1] != '\'')
                break;

            var words = ShellWords.Split(line[(equals + 1)..]);
            parameters[line[..equals]] = words.Count == 1 ? words[0] : string.Join(' ', words);
        }

        return parameters;
    }
}
