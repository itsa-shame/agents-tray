using AgentsTray.Core.Services.Installations.Plans;
using AgentsTray.Core.Services.Launch.Commands;
using AgentsTray.Core.Services.Launch.Models;

namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>How an install moves to another version.</summary>
public abstract record SwitchPlan
{
    /// <summary>The method's own command (run in a terminal, so its questions and progress show).</summary>
    public sealed record Run(ProcessStartSpec Spec) : SwitchPlan
    {
        /// <summary>The command as a shell would show it.</summary>
        public string Display => string.Join(' ', new[] { Spec.FileName }.Concat(Spec.Arguments).Select(Quote));

        private static string Quote(string part)
        {
            return part.Length > 0 && part.All(c => char.IsLetterOrDigit(c) || "-_./:\\@=".Contains(c))
                ? part
                : ShellQuote.Posix(part);
        }
    }

    /// <summary>The Antigravity CLI's script install: the app downloads the build, checks its hash and swaps the binary.</summary>
    public sealed record ReplaceAgy(string Executable) : SwitchPlan;

    /// <summary>
    ///     An agent's own installer has no uninstaller: the CLI removes these files and folders itself (
    ///     <see cref="UninstallPlans" />).
    /// </summary>
    public sealed record RemoveFiles(IReadOnlyList<string> Paths) : SwitchPlan
    {
        public string Display => string.Join(", ", Paths);
    }

    public sealed record Unsupported(SwitchBlock Reason, string? Tool = null) : SwitchPlan;
}