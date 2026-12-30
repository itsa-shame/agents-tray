using System.Collections;
using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Clients.Hub;

/// <summary>
///     The process's environment as an agent reports it when it registers, so a test can read what the app gave it (a
///     launch configuration's variables, AGENTS_TOOLKIT_ACCOUNT, CODEX_HOME). A variable whose name looks like a secret
///     (a token, key, secret, password, credential or cookie) is reported only as <c>&lt;set&gt;</c>.
/// </summary>
public static class EnvironmentReport
{
    public const string Hidden = "<set>";

    private static readonly string[] SecretMarks = ["TOKEN", "KEY", "SECRET", "PASSWORD", "CREDENTIAL", "COOKIE"];

    public static JsonObject Current()
    {
        var report = new JsonObject();
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
            if (entry.Key is string name && entry.Value is string value)
                report[name] = IsSecret(name) ? Hidden : value;

        return report;
    }

    public static bool IsSecret(string name)
    {
        return SecretMarks.Any(mark => name.Contains(mark, StringComparison.OrdinalIgnoreCase));
    }
}
