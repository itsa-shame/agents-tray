using System.Globalization;

namespace AgentsTray.Core.Text;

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
        var (day, hour, minute) = language == Language.Ru ? (" д", " ч", " мин") : ("d", "h", "m");
        if (totalMinutes < 1)
        {
            return "<1" + minute;
        }

        var days = totalMinutes / MinutesPerDay;
        var hours = totalMinutes % MinutesPerDay / 60;
        var minutes = totalMinutes % 60;
        if (days > 0)
        {
            return Join(days + day, hours > 0 ? hours + hour : null);
        }

        return hours > 0 ? Join(hours + hour, minutes > 0 ? minutes + minute : null) : minutes + minute;
    }

    public static string Percent(double value) =>
        Math.Round(Math.Clamp(value, 0, 100), MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) + "%";

    private static string Join(string first, string? second) => second is null ? first : first + " " + second;
}
