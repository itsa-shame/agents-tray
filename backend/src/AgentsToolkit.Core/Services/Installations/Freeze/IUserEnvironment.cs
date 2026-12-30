namespace AgentsToolkit.Core.Services.Installations.Freeze;

/// <summary>
///     The user's own environment variables, the ones every new session starts with: on Windows the user's variables
///     (<c>HKCU\Environment</c>), on Linux a file of the app's own in <c>~/.config/environment.d</c>, on macOS a marked
///     block in <c>~/.zprofile</c> (zsh, the default shell, reads it in every Terminal window).
/// </summary>
public interface IUserEnvironment
{
    /// <summary>Where the variable is kept, for the settings page (a registry key or a file).</summary>
    string Where { get; }

    string? Get(string name);

    /// <summary>Sets the variable, or removes it when <paramref name="value" /> is null.</summary>
    void Set(string name, string? value);
}