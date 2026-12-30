using System.Globalization;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Common.Text;

public static class Formatting
{
    private const long MinutesPerDay = 24 * 60;

    /// <summary>412k, 1.2M: rounded to thousands, millions cut to one decimal.</summary>
    public static string Tokens(long count)
    {
        if (count >= 1_000_000)
        {
            var millions = Math.Floor(count / 100_000.0) / 10;
            return millions.ToString("0.#", CultureInfo.InvariantCulture) + "M";
        }

        return count >= 1_000
            ? Math.Round(count / 1_000.0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) + "k"
            : count.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>A countdown or an age with at most two units: 3d 4h, 2h 14m, 45m, &lt;1m.</summary>
    public static string Duration(TimeSpan span, Language language)
    {
        var totalMinutes = Math.Max(0L, (long)Math.Floor(span.TotalMinutes));
        var t = Texts.For(language);
        if (totalMinutes < 1) return t.DurationUnderMinute;

        var days = totalMinutes / MinutesPerDay;
        var hours = totalMinutes % MinutesPerDay / 60;
        var minutes = totalMinutes % 60;
        if (days > 0) return Join(Unit(t.DurationDays, days), hours > 0 ? Unit(t.DurationHours, hours) : null);

        return hours > 0
            ? Join(Unit(t.DurationHours, hours), minutes > 0 ? Unit(t.DurationMinutes, minutes) : null)
            : Unit(t.DurationMinutes, minutes);
    }

    /// <summary>A size in the language's units, decimal (MB = 10⁶ bytes, as downloads count): 950 KB, 12.4 MB, 1.2 GB.</summary>
    public static string Size(long bytes, Language language)
    {
        var t = Texts.For(language);
        var (value, unit) = bytes switch
        {
            >= 1_000_000_000 => (bytes / 1e9, t.SizeGigabytes),
            >= 1_000_000 => (bytes / 1e6, t.SizeMegabytes),
            >= 1_000 => (bytes / 1e3, t.SizeKilobytes),
            _ => (Math.Max(0, bytes), t.SizeBytes)
        };
        var number = value >= 100 || bytes < 1_000
            ? Math.Round(value).ToString(CultureInfo.InvariantCulture)
            : (Math.Floor(value * 10) / 10).ToString("0.#", CultureInfo.InvariantCulture);
        return string.Format(CultureInfo.InvariantCulture, unit, language == Language.Ru ? number.Replace('.', ',') : number);
    }

    public static string Percent(double value)
    {
        return Math.Round(Math.Clamp(value, 0, 100), MidpointRounding.AwayFromZero)
            .ToString(CultureInfo.InvariantCulture) + "%";
    }

    private static string Join(string first, string? second)
    {
        return second is null ? first : first + " " + second;
    }

    private static string Unit(string format, long value)
    {
        return string.Format(CultureInfo.InvariantCulture, format, value);
    }
}