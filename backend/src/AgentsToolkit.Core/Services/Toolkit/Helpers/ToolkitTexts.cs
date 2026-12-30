using System.Globalization;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     An entry's value as a person reads it in a conflict: its own text where it has one (the file as its agent keeps
///     it), else its form written out (a skill's <c>SKILL.md</c> and its other files' names).
/// </summary>
public static class ToolkitTexts
{
    public static string Of(ToolkitItem value)
    {
        if (value.Natives.Count > 0)
            return value.Natives.OrderBy(pair => pair.Key, StringComparer.Ordinal).First().Value;

        return value.Item switch
        {
            PortableSkill skill => Skill(skill),
            PortableRule rule => (rule.Globs.Count > 0 ? $"paths: {string.Join(", ", rule.Globs)}\n\n" : "") + rule.Body,
            PortableAgent agent => $"{agent.Description}\n\n{agent.Instructions}",
            PortableServer server => Server(server),
            _ => ""
        };
    }

    private static string Skill(PortableSkill skill)
    {
        var others = skill.Files.Where(file => file.Path != PortableSkill.Manifest)
            .Select(file => string.Create(CultureInfo.InvariantCulture, $"+ {file.Path} ({file.Content.Length} bytes)"))
            .ToList();
        return others.Count > 0 ? $"{skill.ManifestText}\n\n{string.Join('\n', others)}" : skill.ManifestText;
    }

    private static string Server(PortableServer server)
    {
        var lines = server.Kind == PortableServerKind.Stdio
            ? [string.Join(' ', [server.Command, .. server.Arguments]), .. server.Environment.Select(pair => $"{pair.Key}={pair.Value}")]
            : new List<string> { server.Url }.Concat(server.Headers.Select(pair => $"{pair.Key}: {pair.Value}"));
        return string.Join('\n', lines);
    }
}
