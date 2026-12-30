using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Common.Text;

namespace AgentsToolkit.WinUI.Tests.Common.Text;

public class FormattingTests
{
    [Theory]
    [InlineData(999, "999")]
    [InlineData(1_000, "1k")]
    [InlineData(412_400, "412k")]
    [InlineData(1_000_000, "1M")]
    [InlineData(1_250_000, "1.2M")]
    public void Tokens_are_short(long count, string expected)
    {
        Assert.Equal(expected, Formatting.Tokens(count));
    }

    [Theory]
    [InlineData(30, "<1m", "<1 мин")]
    [InlineData(45 * 60, "45m", "45 мин")]
    [InlineData(2 * 3600 + 14 * 60, "2h 14m", "2 ч 14 мин")]
    [InlineData(3 * 3600, "3h", "3 ч")]
    [InlineData(3 * 86400 + 4 * 3600 + 59 * 60, "3d 4h", "3 д 4 ч")]
    public void Durations_use_two_units_at_most(int seconds, string english, string russian)
    {
        var span = TimeSpan.FromSeconds(seconds);
        Assert.Equal(english, Formatting.Duration(span, Language.En));
        Assert.Equal(russian, Formatting.Duration(span, Language.Ru));
    }

    [Fact]
    public void Negative_durations_count_as_zero()
    {
        Assert.Equal("<1m", Formatting.Duration(TimeSpan.FromMinutes(-5), Language.En));
    }

    [Theory]
    [InlineData(0.4, "0%")]
    [InlineData(41.6, "42%")]
    [InlineData(140, "100%")]
    [InlineData(-3, "0%")]
    public void Percent_is_clamped_and_rounded(double value, string expected)
    {
        Assert.Equal(expected, Formatting.Percent(value));
    }

    [Theory]
    [InlineData(1, "сессия")]
    [InlineData(2, "сессии")]
    [InlineData(5, "сессий")]
    [InlineData(11, "сессий")]
    [InlineData(21, "сессия")]
    [InlineData(22, "сессии")]
    [InlineData(112, "сессий")]
    public void Russian_plurals(long n, string expected)
    {
        Assert.Equal(expected, Plural.Ru(n, "сессия", "сессии", "сессий"));
    }

    [Fact]
    public void Language_codes_round_trip_and_default_to_english()
    {
        Assert.Equal(Language.Ru, LanguageCodes.Parse("ru"));
        Assert.Equal(Language.Ru, LanguageCodes.Parse(" RU "));
        Assert.Equal(Language.En, LanguageCodes.Parse("de"));
        Assert.Equal(Language.En, LanguageCodes.Parse(null));
        Assert.Equal("ru", LanguageCodes.Code(Language.Ru));
        Assert.Equal("en", LanguageCodes.Code(Language.En));
    }
}