using System.Globalization;

namespace AgentsToolkit.WinUI.Common.Controls;

/// <summary>An option of a <see cref="SelectBox" />: the value its command gets and the text it shows.</summary>
public sealed record SelectOption(object Value, string Text)
{
    /// <summary>The AutomationId of an option's row in the open list: <c>select-option:</c> and its value, never its text.</summary>
    public static string IdOf(object value)
    {
        return "select-option:" + Convert.ToString(value, CultureInfo.InvariantCulture);
    }
}
