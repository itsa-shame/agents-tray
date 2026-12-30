using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     An entry's parts as texts for the history's diff (docs/toolkit-history/PLAN.md, T7, T8): a skill's files, a
///     rule's body, a subagent's instructions, the fields of each kind one per line, and each agent's own text. An MCP
///     server's variables and headers show their names with a fingerprint of the value, and its own texts only as a
///     fingerprint: they hold the values. A fingerprint changes with the value and tells nothing of it.
/// </summary>
public static class EntryTexts
{
    public const string Mask = "••••";

    private const string BodyName = "body";
    private const string InstructionsName = "instructions";
    private const string SettingsName = "settings";

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static IReadOnlyList<EntryText> Of(ToolkitItem? entry)
    {
        if (entry is null) return [];

        List<EntryText> parts = entry.Item switch
        {
            PortableSkill skill => skill.Files.OrderBy(file => file.Path, StringComparer.Ordinal).Select(FileText).ToList(),
            PortableRule rule => [Text(ToolkitTextKind.Body, BodyName, rule.Body), Settings(RuleSettings(rule))],
            PortableAgent agent =>
                [Text(ToolkitTextKind.Instructions, InstructionsName, agent.Instructions), Settings(AgentSettings(agent))],
            PortableServer server => [Settings(ServerSettings(server))],
            _ => new List<EntryText>()
        };

        var hidden = entry.Item is PortableServer;
        foreach (var (format, text) in entry.Natives.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            parts.Add(hidden
                ? Text(ToolkitTextKind.HiddenNative, format, Mask + Fingerprint(text, 8))
                : Text(ToolkitTextKind.Native, format, text));

        return parts;
    }

    /// <summary>A short hash of the value: equal values give the same, a changed value another.</summary>
    public static string Fingerprint(string value, int length = 4)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..length];
    }

    private static EntryText FileText(PortableFile file)
    {
        var text = file.Content.Contains((byte)0) ? null : Decode(file.Content);
        return new EntryText(ToolkitTextKind.File, file.Path, text, file.Content.LongLength, Digest(file.Content));
    }

    private static string Digest(byte[] content)
    {
        return Convert.ToHexStringLower(SHA256.HashData(content));
    }

    private static string? Decode(byte[] content)
    {
        try
        {
            return StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static IEnumerable<string> RuleSettings(PortableRule rule)
    {
        return [..List("globs", rule.Globs), $"onDemand: {(rule.OnDemand ? "true" : "false")}"];
    }

    private static IEnumerable<string> AgentSettings(PortableAgent agent)
    {
        return [$"description: {agent.Description}", ..List("extras", agent.Extras)];
    }

    private static IEnumerable<string> ServerSettings(PortableServer server)
    {
        var lines = new List<string> { $"kind: {server.Kind.ToString().ToLowerInvariant()}" };
        if (server.Command.Length > 0) lines.Add($"command: {server.Command}");
        lines.AddRange(List("args", server.Arguments));
        lines.AddRange(Masked("env", server.Environment));
        if (server.Url.Length > 0) lines.Add($"url: {server.Url}");
        lines.AddRange(Masked("headers", server.Headers));
        lines.AddRange(List("extras", server.Extras));
        return lines;
    }

    private static IEnumerable<string> List(string name, IReadOnlyList<string> items)
    {
        return items.Count == 0 ? [] : [$"{name}:", ..items.Select(item => $"  - {item}")];
    }

    private static IEnumerable<string> Masked(string name, IReadOnlyList<KeyValuePair<string, string>> pairs)
    {
        return pairs.Count == 0
            ? []
            : [$"{name}:", ..pairs.Select(pair => $"  {pair.Key}: {Mask}{Fingerprint(pair.Value)}")];
    }

    private static EntryText Settings(IEnumerable<string> lines)
    {
        return Text(ToolkitTextKind.Settings, SettingsName, string.Join('\n', lines) + "\n");
    }

    private static EntryText Text(ToolkitTextKind kind, string name, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return new EntryText(kind, name, text, bytes.LongLength, Digest(bytes));
    }
}
