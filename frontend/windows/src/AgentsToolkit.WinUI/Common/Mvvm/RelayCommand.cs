namespace AgentsToolkit.WinUI.Common.Mvvm;

/// <summary>A command over a delegate, with an optional rule for when it can run (MAUI's Command, without MAUI).</summary>
public sealed partial class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter)) execute();
    }

    /// <summary>The rule's answer may have changed: bound buttons ask again.</summary>
    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
///     A command that takes a <typeparamref name="T" />: the bound parameter as it is, or a string a XAML attribute
///     gave for a number or an enum. Any other parameter, and null for a value type, cannot run.
/// </summary>
public sealed partial class RelayCommand<T>(Action<T> execute, Func<T, bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return TryConvert(parameter, out var value) && (canExecute?.Invoke(value) ?? true);
    }

    public void Execute(object? parameter)
    {
        if (TryConvert(parameter, out var value) && (canExecute?.Invoke(value) ?? true)) execute(value);
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    private static bool TryConvert(object? parameter, out T value)
    {
        switch (parameter)
        {
            case T typed:
                value = typed;
                return true;
            case null when default(T) is null:
                value = default!;
                return true;
            case string text when typeof(T) == typeof(int) && int.TryParse(text, out var number):
                value = (T)(object)number;
                return true;
            case string text when typeof(T).IsEnum && Enum.TryParse(typeof(T), text, true, out var parsed):
                value = (T)parsed;
                return true;
            default:
                value = default!;
                return false;
        }
    }
}
