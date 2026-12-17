namespace AgentsTray.Core.Services.Subscriptions.Transfer.Helpers;

/// <summary>Names and texts of portable entries, made safe to write and to compare.</summary>
internal static class PortableNames
{
    /// <summary>
    ///     An entry's name as a file or folder name: letters, digits, '-', '_' and '.' stay, anything else becomes '-',
    ///     and a name of dots alone (a parent folder) is refused.
    /// </summary>
    /// <exception cref="IOException">Nothing of the name is left to write under.</exception>
    public static string FileName(string name)
    {
        var safe = new string(name.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '-').ToArray());
        return safe.Trim('.').Length > 0
            ? safe
            : throw new IOException($"'{name}' cannot be the name of a file.");
    }

    /// <summary>A skill's name as its folder's name, unchanged: one that would leave the skills' folder is refused.</summary>
    /// <exception cref="IOException">The name has a path separator or is a parent folder.</exception>
    public static string FolderName(string name)
    {
        return name.Trim('.', ' ').Length > 0 && name.IndexOfAny(['/', '\\', ':']) < 0
            ? name
            : throw new IOException($"'{name}' cannot be the name of a folder.");
    }

    /// <summary>Whether two texts say the same: line ends and the empty lines at the end do not count.</summary>
    public static bool SameText(string one, string other)
    {
        return Normalized(one) == Normalized(other);
    }

    public static string Normalized(string text)
    {
        return text.Replace("\r\n", "\n").TrimEnd('\n', ' ', '\t');
    }
}
