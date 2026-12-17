using System.Security.Cryptography;
using System.Text;
using AgentsTray.Core.Services.Subscriptions.Transfer.Helpers;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Toolkit.Helpers;

/// <summary>
///     The two hashes of an entry (docs/shared-toolkit/PLAN.md, K2): the native one changes with any edit of the entry
///     as its folder holds it; the neutral one only with what another agent would take of it, so the copies of one entry
///     in Claude Code, Codex and Antigravity share it. Line ends and the empty lines at a text's ends do not count.
/// </summary>
public static class ToolkitHashes
{
    /// <summary>Between two pairs of a server's variables or headers: a character no value has.</summary>
    private static readonly string PairSeparator = ((char)1).ToString();

    public static string Native(PortableItem item)
    {
        return item.Native is { } native ? Sha($"native\n{native.Format}\n{native.Text}") : Neutral(item);
    }

    /// <exception cref="ArgumentException">An entry of no kind the toolkit knows.</exception>
    public static string Neutral(PortableItem item)
    {
        return Sha(item switch
        {
            PortableSkill skill => "skill\n" + string.Join('\n',
                skill.Files.Select(file => $"{file.Path}\0{Convert.ToHexString(SHA256.HashData(file.Content))}")),
            PortableRule rule => $"rule\n{Text(rule.Body)}\0{string.Join('\0', rule.Globs)}\0{rule.OnDemand}",
            PortableAgent agent => $"agent\n{agent.Description.Trim()}\0{Text(agent.Instructions)}",
            PortableServer server => $"server\n{server.Kind}\0{server.Command}\0{string.Join('\0', server.Arguments)}\0" +
                                     $"{Pairs(server.Environment)}\0{server.Url}\0{Pairs(server.Headers)}",
            PortableText text => "text\n" + Text(text.Text),
            _ => throw new ArgumentException($"No hash for a {item.GetType().Name}.", nameof(item))
        });
    }

    private static string Text(string text)
    {
        return PortableNames.Normalized(text).TrimStart('\n');
    }

    private static string Pairs(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        return string.Join(PairSeparator, pairs.Select(pair => $"{pair.Key}={pair.Value}"));
    }

    private static string Sha(string text)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
