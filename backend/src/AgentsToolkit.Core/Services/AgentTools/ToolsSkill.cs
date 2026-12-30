using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;

namespace AgentsToolkit.Core.Services.AgentTools;

/// <summary>
///     The skill that tells an agent when and how to use the tray's MCP server (docs/mcp-tokens/PLAN.md): the folder
///     <see cref="Name" /> among the agent's skills, written with the token the user ticked it in and gone with it. The
///     file says in its frontmatter that the tray keeps it; without that line it is the user's own and stays as it is.
/// </summary>
public static partial class ToolsSkill
{
    public const string Name = "agents-toolkit";

    private const string Manifest = "SKILL.md";
    private const string Resource = "AgentsToolkit.AgentTools.SKILL.md";

    /// <summary>The skill as this build has it, with line feeds.</summary>
    public static string Text { get; } = Load();

    /// <summary>Whether a skill's <c>SKILL.md</c> is the tray's, of any version.</summary>
    public static bool IsOwn(string manifest)
    {
        return OwnPattern().IsMatch(manifest);
    }

    /// <summary>Whether a child of an agent's skills folder is the tray's skill: no copy between folders carries it.</summary>
    public static bool IsOwnFolder(FileSystemInfo child)
    {
        return child is DirectoryInfo { Name: Name, LinkTarget: null } folder &&
               ReadManifest(Path.Combine(folder.FullName, Manifest)) is { } manifest && IsOwn(manifest);
    }

    /// <summary>Sets the skill, brought up to this build, or removes the tray's own; everything else stays.</summary>
    /// <param name="skillsFolder">The agent's skills folder. A link leads to another agent's: nothing is removed through it.</param>
    /// <returns>Whether something was changed; null when the name is taken by a skill of the user's own, which stays.</returns>
    /// <exception cref="IOException">The file cannot be read or written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder is not writable.</exception>
    public static bool? Apply(string skillsFolder, bool wanted)
    {
        var folder = Path.Combine(skillsFolder, Name);
        var file = Path.Combine(folder, Manifest);
        var current = ReadManifest(file);
        if (current is null ? Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any() : !IsOwn(current))
            return wanted ? null : false;

        if (!wanted)
        {
            if (current is null || new DirectoryInfo(skillsFolder).LinkTarget is not null) return false;

            File.Delete(file);
            if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
            return true;
        }

        if (current == Text) return false;

        SharedFile.WriteAllTextAtomic(file, Text);
        return true;
    }

    private static string? ReadManifest(string file)
    {
        return File.Exists(file) ? SharedFile.ReadAllText(file) : null;
    }

    private static string Load()
    {
        using var stream = typeof(ToolsSkill).Assembly.GetManifestResourceStream(Resource) ??
                           throw new InvalidOperationException("The skill is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    /// <summary>The line of the frontmatter's <c>metadata</c>; the same words in the text below it do not count.</summary>
    [GeneratedRegex(@"\A---\r?\n(?:(?!---).*\r?\n)*?[ \t]+managed-by:[ \t]*agents-toolkit[ \t]*\r?\n")]
    private static partial Regex OwnPattern();
}
