namespace AgentsToolkit.WinUI.Components.Machines.Models;

/// <summary>How a piece of a run's output is coloured (RunStepsView): by what the line says, not by who printed it.</summary>
public enum OutputKind
{
    /// <summary>Text as it is: the output's own colour.</summary>
    Plain,

    /// <summary>Progress nobody needs to read (apt's Get:, Unpacking, Setting up…): faint.</summary>
    Quiet,

    /// <summary>An error and the indented lines under it (apt's E:, Err: and its hashes).</summary>
    Error,

    /// <summary>A warning, or an attempt that failed and is tried again.</summary>
    Warning,

    /// <summary>What was installed, done, a success the tool reports.</summary>
    Success,

    /// <summary>An address inside a line.</summary>
    Link
}

/// <summary>A piece of one output line and its colour.</summary>
public readonly record struct OutputSpan(string Text, OutputKind Kind);
