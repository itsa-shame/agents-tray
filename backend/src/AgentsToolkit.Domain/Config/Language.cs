namespace AgentsToolkit.Domain.Config;

public enum Language
{
    En,
    Ru
}

public static class LanguageCodes
{
    /// <summary>Every language the app speaks, in menu order.</summary>
    public static IReadOnlyList<Language> All { get; } = [Language.En, Language.Ru];

    public static Language Parse(string? code)
    {
        return string.Equals(code?.Trim(), "ru", StringComparison.OrdinalIgnoreCase) ? Language.Ru : Language.En;
    }

    public static string Code(Language language)
    {
        return language == Language.Ru ? "ru" : "en";
    }
}
