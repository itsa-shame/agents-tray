using System.Text;

namespace AgentsTray.Core.Services.Subscriptions.Transfer.Models;

/// <summary>
///     A skill: its folder's name and every file in it (<c>SKILL.md</c> and what it brings along), by path relative to
///     the folder with '/' between the parts, in ordinal order. All three agents read the Agent Skills format, so a
///     skill is carried as it is.
/// </summary>
public sealed record PortableSkill(string Name, IReadOnlyList<PortableFile> Files) : PortableItem(Name)
{
    public const string Manifest = "SKILL.md";

    /// <summary>The skill's <c>SKILL.md</c>; empty without one.</summary>
    public string ManifestText => Files.FirstOrDefault(file => file.Path == Manifest) is { } manifest
        ? Encoding.UTF8.GetString(manifest.Content)
        : "";
}
