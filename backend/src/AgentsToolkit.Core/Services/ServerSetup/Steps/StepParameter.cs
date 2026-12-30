using System.Text.RegularExpressions;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>
///     One value a step script gets in its preamble (<c>name='value'</c>): each name has a strict pattern its value must
///     match before it is quoted, so nothing the server runs comes from outside unchecked.
/// </summary>
public sealed partial record StepParameter
{
    public string Name { get; }

    public string Value { get; }

    /// <summary>The preamble's line: <c>name='value'</c>.</summary>
    public string Line => $"{Name}={ShellQuote.Posix(Value)}";

    /// <summary>The names the scripts read, each with the pattern its value must match.</summary>
    private static readonly IReadOnlyDictionary<string, Regex> Patterns = new Dictionary<string, Regex>(StringComparer.Ordinal)
    {
        ["owner"] = OwnerPattern(),
        ["key"] = KeyPattern(),
        ["job_token"] = TokenPattern(),
        ["command"] = CommandPattern(),
        ["url"] = UrlPattern(),
        ["runner"] = RunnerPattern(),
        ["agents_sudo"] = YesNoPattern()
    };

    /// <exception cref="ArgumentException">A name no script reads, or a value its pattern refuses.</exception>
    public StepParameter(string name, string value)
    {
        if (!Patterns.TryGetValue(name, out var pattern))
            throw new ArgumentException($"No step reads a parameter \"{name}\".", nameof(name));
        if (!pattern.IsMatch(value))
            throw new ArgumentException($"Not a value for the step parameter \"{name}\".", nameof(value));

        Name = name;
        Value = value;
    }

    public static StepParameter Owner(string owner) => new("owner", owner);

    public static StepParameter Key(string key) => new("key", key);

    public static StepParameter JobToken(string token) => new("job_token", token);

    /// <summary>Whether the service user may also run anything as root without a password: yes or no.</summary>
    public static StepParameter AgentsSudo(bool allowed) => new("agents_sudo", allowed ? "yes" : "no");

    /// <summary>The install's owner: the tray install's id, 128 bits in hex.</summary>
    [GeneratedRegex(@"\A[0-9a-f]{32}\z")]
    private static partial Regex OwnerPattern();

    /// <summary>An OpenSSH public key line: type, base64 blob, an optional one-line comment without control characters.</summary>
    [GeneratedRegex(@"\A[a-z0-9@.-]{3,64} [A-Za-z0-9+/]+={0,2}( [^\x00-\x1f\x7f]{1,200})?\z")]
    private static partial Regex KeyPattern();

    /// <summary>A job's token: new for each run of a step, 16 to 64 hex digits.</summary>
    [GeneratedRegex(@"\A[0-9a-f]{16,64}\z")]
    private static partial Regex TokenPattern();

    /// <summary>An agent's command in ~/.local/bin.</summary>
    [GeneratedRegex(@"\A(claude|codex|agy)\z")]
    private static partial Regex CommandPattern();

    /// <summary>A vendor's installer script: https, no quotes, spaces or shell characters.</summary>
    [GeneratedRegex(@"\Ahttps://[A-Za-z0-9.-]+(:[0-9]{1,5})?(/[A-Za-z0-9._~/-]*)?\z")]
    private static partial Regex UrlPattern();

    /// <summary>The shell an installer script is piped to.</summary>
    [GeneratedRegex(@"\A(bash|sh)\z")]
    private static partial Regex RunnerPattern();

    [GeneratedRegex(@"\A(yes|no)\z")]
    private static partial Regex YesNoPattern();
}
