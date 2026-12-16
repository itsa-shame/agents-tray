namespace AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

/// <summary>One field of a frontmatter being written: a single value on the key's line, or a block list.</summary>
public sealed record FrontmatterField(string Key, IReadOnlyList<string> Values, bool AsList)
{
    public static FrontmatterField Scalar(string key, string value)
    {
        return new FrontmatterField(key, [value], false);
    }

    public static FrontmatterField List(string key, IReadOnlyList<string> values)
    {
        return new FrontmatterField(key, values, true);
    }
}
