namespace AgentsToolkit.Domain.Config;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Win = 1,
    Ctrl = 2,
    Alt = 4,
    Shift = 8
}

/// <summary>What a global shortcut does.</summary>
public enum HotkeyAction
{
    /// <summary>Opens the card next to the tray, or hides it.</summary>
    ToggleCard,

    /// <summary>Starts the selected tile's agent in the default folder.</summary>
    NewAgent,

    /// <summary>Opens the session history.</summary>
    History
}

/// <summary>
///     A global shortcut: modifiers and one key, written as Windows writes them ("Win+Ctrl+Alt+Shift+A").
///     It needs Ctrl, Alt or Win: Shift alone would only change what a key types.
/// </summary>
public sealed record Hotkey(HotkeyModifiers Modifiers, string Key)
{
    private static readonly (HotkeyModifiers Modifier, string Name)[] Order =
    [
        (HotkeyModifiers.Win, "Win"),
        (HotkeyModifiers.Ctrl, "Ctrl"),
        (HotkeyModifiers.Alt, "Alt"),
        (HotkeyModifiers.Shift, "Shift")
    ];

    public string Text =>
        string.Join("+", Order.Where(m => Modifiers.HasFlag(m.Modifier)).Select(m => m.Name).Append(Key));

    public static bool IsAllowed(HotkeyModifiers modifiers, string key)
    {
        return (modifiers & (HotkeyModifiers.Ctrl | HotkeyModifiers.Alt | HotkeyModifiers.Win)) != 0 &&
               HotkeyKeys.Normalize(key) is not null;
    }

    /// <summary>A recorded key combination as a shortcut; null without Ctrl, Alt or Win, or without a known key.</summary>
    public static Hotkey? FromChord(KeyChord chord)
    {
        return chord.Key is { } key && IsAllowed(chord.Modifiers, key)
            ? new Hotkey(chord.Modifiers, HotkeyKeys.Normalize(key)!)
            : null;
    }

    /// <summary>"Ctrl+Alt+A" in any order and case; null when it is not an allowed shortcut.</summary>
    public static Hotkey? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var parts = text.Split('+').Select(part => part.Trim()).ToList();
        if (parts.Any(part => part.Length == 0)) return null;

        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            if (ModifierOf(part) is not { } modifier) return null;

            modifiers |= modifier;
        }

        return HotkeyKeys.Normalize(parts[^1]) is { } key && IsAllowed(modifiers, key)
            ? new Hotkey(modifiers, key)
            : null;
    }

    private static HotkeyModifiers? ModifierOf(string name)
    {
        return name.ToLowerInvariant() switch
        {
            "win" or "windows" => HotkeyModifiers.Win,
            "ctrl" or "control" => HotkeyModifiers.Ctrl,
            "alt" => HotkeyModifiers.Alt,
            "shift" => HotkeyModifiers.Shift,
            _ => null
        };
    }
}

/// <summary>The keys a shortcut can use, by name, with their Windows virtual-key codes.</summary>
public static class HotkeyKeys
{
    private static readonly IReadOnlyList<(string Name, int Code)> Keys = Build();

    private static readonly Dictionary<string, (string Name, int Code)> ByName =
        Keys.ToDictionary(k => k.Name, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<int, string> ByCode = Keys.ToDictionary(k => k.Code, k => k.Name);

    /// <summary>The key's name as shortcuts write it ("pageup" → "PageUp"); null for keys a shortcut cannot use.</summary>
    public static string? Normalize(string name)
    {
        return ByName.TryGetValue(name, out var key) ? key.Name : null;
    }

    public static int? WindowsCode(string name)
    {
        return ByName.TryGetValue(name, out var key) ? key.Code : null;
    }

    public static string? FromWindowsCode(int code)
    {
        return ByCode.GetValueOrDefault(code);
    }

    private static List<(string, int)> Build()
    {
        var keys = new List<(string, int)>();
        keys.AddRange(Enumerable.Range('A', 26).Select(c => (((char)c).ToString(), c)));
        keys.AddRange(Enumerable.Range('0', 10).Select(c => (((char)c).ToString(), c)));
        keys.AddRange(Enumerable.Range(1, 24).Select(n => ($"F{n}", 0x6F + n)));
        keys.AddRange(
        [
            ("Space", 0x20), ("PageUp", 0x21), ("PageDown", 0x22), ("End", 0x23), ("Home", 0x24),
            ("Left", 0x25), ("Up", 0x26), ("Right", 0x27), ("Down", 0x28), ("Insert", 0x2D), ("Delete", 0x2E),
            ("Backquote", 0xC0)
        ]);
        return keys;
    }
}

/// <summary>The keys pressed while a shortcut is recorded; <see cref="Key" /> is null for a key a shortcut cannot use.</summary>
public sealed record KeyChord(HotkeyModifiers Modifiers, string? Key);

public enum HotkeyProblem
{
    None,

    /// <summary>No Ctrl, Alt or Win, or a key a shortcut cannot use.</summary>
    NeedsModifier,

    /// <summary>Another action has this shortcut (<see cref="HotkeyCheck.Other" />).</summary>
    UsedElsewhere
}

/// <summary>What a recorded chord would become for an action.</summary>
public sealed record HotkeyCheck(Hotkey? Hotkey, HotkeyProblem Problem, HotkeyAction? Other = null);

/// <summary>The global shortcuts (config <c>hotkeys</c>); each action has at most one, and no two share one.</summary>
public sealed record Hotkeys(Hotkey? ToggleCard = null, Hotkey? NewAgent = null, Hotkey? History = null)
{
    public static readonly Hotkeys None = new();

    public static IReadOnlyList<HotkeyAction> Actions { get; } =
        [HotkeyAction.ToggleCard, HotkeyAction.NewAgent, HotkeyAction.History];

    /// <summary>The action's stored name.</summary>
    public static string Code(HotkeyAction action)
    {
        return action switch
        {
            HotkeyAction.ToggleCard => "toggleCard",
            HotkeyAction.NewAgent => "newAgent",
            _ => "history"
        };
    }

    /// <summary>The action with this stored name; null for a name it does not know.</summary>
    public static HotkeyAction? ParseAction(string? code)
    {
        return Actions.Where(action => Code(action) == code).Select(action => (HotkeyAction?)action).FirstOrDefault();
    }

    public Hotkey? For(HotkeyAction action)
    {
        return action switch
        {
            HotkeyAction.ToggleCard => ToggleCard,
            HotkeyAction.NewAgent => NewAgent,
            _ => History
        };
    }

    public Hotkeys With(HotkeyAction action, Hotkey? hotkey)
    {
        return action switch
        {
            HotkeyAction.ToggleCard => this with { ToggleCard = hotkey },
            HotkeyAction.NewAgent => this with { NewAgent = hotkey },
            _ => this with { History = hotkey }
        };
    }

    /// <summary>The other action that has <paramref name="hotkey" />, if any.</summary>
    public HotkeyAction? UsedBy(Hotkey hotkey, HotkeyAction except)
    {
        return Actions.Where(action => action != except && For(action) == hotkey)
            .Select(action => (HotkeyAction?)action).FirstOrDefault();
    }

    /// <summary>The shortcut a recorded chord gives <paramref name="action" />, or why it cannot have it.</summary>
    public HotkeyCheck Check(HotkeyAction action, KeyChord chord)
    {
        if (Hotkey.FromChord(chord) is not { } hotkey) return new HotkeyCheck(null, HotkeyProblem.NeedsModifier);

        return UsedBy(hotkey, action) is { } other
            ? new HotkeyCheck(hotkey, HotkeyProblem.UsedElsewhere, other)
            : new HotkeyCheck(hotkey, HotkeyProblem.None);
    }

    public IReadOnlyList<(HotkeyAction Action, Hotkey Hotkey)> Assigned()
    {
        return Actions.Where(action => For(action) is not null).Select(action => (action, For(action)!)).ToList();
    }
}