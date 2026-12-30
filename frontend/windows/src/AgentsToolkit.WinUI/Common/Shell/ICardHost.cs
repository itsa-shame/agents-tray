using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>Where actions show their questions and errors: the card, opened first if needed.</summary>
public interface ICardHost
{
    /// <summary>The UI thread's queue: what a background thread hands the UI goes through it.</summary>
    DispatcherQueue Dispatcher { get; }

    /// <summary>The window a folder picker belongs to: the settings window while it is open, else the card.</summary>
    Window? PickerOwner { get; }

    /// <summary>Opens the card (if hidden) and returns its content's root for a dialog.</summary>
    XamlRoot ShowCardForDialog();

    /// <summary>The root a dialog goes to: the settings window's while it is the active one, else the card's (opened).</summary>
    XamlRoot DialogRoot();

    /// <summary>While a dialog or picker is open, losing focus must not hide the card.</summary>
    IDisposable HoldOpen();
}
