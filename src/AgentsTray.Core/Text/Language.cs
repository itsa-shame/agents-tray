namespace AgentsTray.Core.Text;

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

    /// <summary>The language's name in itself, as language menus show it whatever the interface language.</summary>
    public static string NativeName(Language language)
    {
        return Texts.For(language).LanguageName;
    }
}

public static class Plural
{
    /// <summary>The form for <paramref name="n" />: English has one and many (1 session, 2 sessions), Russian also few.</summary>
    public static string Pick(Language language, long n, string one, string few, string many)
    {
        return language == Language.Ru ? Ru(n, one, few, many) : Math.Abs(n) == 1 ? one : many;
    }

    /// <summary>Russian plural form: 1 сессия, 2 сессии, 5 сессий, 21 сессия.</summary>
    public static string Ru(long n, string one, string few, string many)
    {
        var abs = Math.Abs(n);
        var lastTwo = abs % 100;
        var last = abs % 10;
        if (last == 1 && lastTwo != 11) return one;

        return last is >= 2 and <= 4 && lastTwo is < 12 or > 14 ? few : many;
    }
}