using System.Text;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;

/// <summary>One step's ssh as the fake server got it.</summary>
/// <param name="Command">The remote command ssh was given.</param>
/// <param name="Password">The wrapper's password line (empty: none), for a wrapper's call.</param>
/// <param name="Script">The script a wrapper got; null for other calls.</param>
/// <param name="Input">Everything stdin carried.</param>
internal sealed record FakeCall(ProcessStartSpec Spec, string Command, string? Password, string? Script, byte[] Input)
{
    public bool IsWrapper => Script is not null;

    public bool AsRoot => Command.EndsWith(" root", StringComparison.Ordinal);

    public static FakeCall Of(ProcessStartSpec spec, byte[] input)
    {
        var command = spec.Arguments[^1];
        if (!command.Contains("agents-toolkit-wrapper", StringComparison.Ordinal))
            return new FakeCall(spec, command, null, null, input);

        var text = Encoding.UTF8.GetString(input);
        var newline = text.IndexOf('\n', StringComparison.Ordinal);
        return new FakeCall(spec, command, text[..newline], text[(newline + 1)..], input);
    }

    /// <summary>Whether this is the step <paramref name="name" /> (its file ends the script).</summary>
    public bool Is(string name)
    {
        return Script is not null && Script.EndsWith(ScriptSource.Text(name), StringComparison.Ordinal);
    }

    /// <summary>Whether this is the helper run through a wrapper with these first words.</summary>
    public bool IsHelperRun(string verb)
    {
        return Script is not null && Script.Contains($"|| set -- '{verb}'", StringComparison.Ordinal);
    }
}
