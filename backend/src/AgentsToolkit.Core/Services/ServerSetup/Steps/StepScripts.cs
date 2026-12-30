using System.Text;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>
///     The scripts a setup sends, composed as the server runs them (docs/remote-agents/PLAN.md, R3): a step script is
///     <c>#!/bin/sh</c>, one checked <c>name='value'</c> line per parameter, <c>lib.sh</c>, then the step's file. The
///     root helper is <c>agents-toolkit-remote.sh</c> with <c>lib.sh</c> in place of <c># @lib</c>; run through a setup
///     login it also gets its arguments in place of <c># @args</c> (left alone in a job, which gets its own).
/// </summary>
public static class StepScripts
{
    public const string Probe = "probe";
    public const string RootCheck = "root-check";
    public const string Prepare = "prepare";
    public const string Packages = "packages";
    public const string ServiceUser = "service-user";
    public const string Linger = "linger";
    public const string InstallHelper = "install-helper";
    public const string Agent = "agent";

    private const string Library = "lib";
    private const string Helper = "agents-toolkit-remote";
    private const string LibraryMark = "# @lib";
    private const string ArgumentsMark = "# @args";

    /// <summary>A step: the preamble with its parameters, the library, the step's own file.</summary>
    public static string Step(string name, params StepParameter[] parameters)
    {
        var script = new StringBuilder("#!/bin/sh\n");
        foreach (var parameter in parameters) script.Append(parameter.Line).Append('\n');
        script.Append(ScriptSource.Text(Library));
        script.Append(ScriptSource.Text(name));
        return script.ToString();
    }

    /// <summary>The helper as installed at <c>/usr/local/lib/agents-toolkit-remote/agents-toolkit-remote</c>.</summary>
    public static string InstalledHelper()
    {
        return HelperText("");
    }

    /// <summary>
    ///     The helper run once through the setup login's wrapper with <paramref name="words" /> as its arguments
    ///     (<c>update &lt;token&gt;</c>, <c>clean &lt;token&gt; …</c>). The job it starts is a copy of this text and gets
    ///     <c>--job …</c> instead, so the line sets them only for a run without <c>--job</c>.
    /// </summary>
    /// <exception cref="ArgumentException">A word that is not a verb, a token or a data kind.</exception>
    public static string HelperRun(params string[] words)
    {
        foreach (var word in words)
            if (!IsHelperWord(word))
                throw new ArgumentException($"Not an argument of the root helper: {word}", nameof(words));

        return HelperText($"[ \"${{1:-}}\" = --job ] || set -- {ShellQuote.Join(words)}");
    }

    /// <summary>The helper's install step: its preamble and library, the step, then the installed helper's text.</summary>
    /// <param name="agentsSudo">The rule also lets the service user run anything as root (the agents' sudo).</param>
    public static string InstallHelperStep(string owner, bool agentsSudo = false)
    {
        return Step(InstallHelper, StepParameter.Owner(owner), StepParameter.AgentsSudo(agentsSudo)) + InstalledHelper();
    }

    private static string HelperText(string arguments)
    {
        var text = ScriptSource.Text(Helper);
        if (!text.Contains(LibraryMark + "\n", StringComparison.Ordinal) ||
            !text.Contains(ArgumentsMark + "\n", StringComparison.Ordinal))
            throw new InvalidOperationException("The helper's text lacks its # @lib or # @args line.");

        return text.Replace(LibraryMark + "\n", ScriptSource.Text(Library), StringComparison.Ordinal)
            .Replace(ArgumentsMark + "\n", arguments.Length == 0 ? "" : arguments + "\n", StringComparison.Ordinal);
    }

    private static bool IsHelperWord(string word)
    {
        return word is "update" or "clean" or "sign-ins" or "transcripts" or "projects" ||
               (word.Length is >= 16 and <= 64 && word.All(c => char.IsAsciiDigit(c) || c is >= 'a' and <= 'f'));
    }
}
