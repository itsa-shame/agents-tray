namespace AgentsToolkit.UI.Common.Shell;

/// <summary>Where actions show their questions and errors: the card, opened first if needed.</summary>
public interface ICardHost
{
    Window? CardWindow { get; }

    /// <summary>The window a folder picker belongs to: the settings window while it is open, else the card.</summary>
    Window? PickerOwner { get; }

    /// <summary>Opens the card (if hidden) and returns its page for an alert.</summary>
    Page ShowCardForDialog();

    /// <summary>The page an alert goes to: the settings window's while it is the active one, else the card's (opened).</summary>
    Page DialogPage();

    /// <summary>While a dialog or picker is open, losing focus must not hide the card.</summary>
    IDisposable HoldOpen();
}