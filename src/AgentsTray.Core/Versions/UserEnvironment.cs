using AgentsTray.Core.IO;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Versions;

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

public static class UserEnvironments
{
    public static IUserEnvironment For(HostOs os, string home)
    {
        return os switch
        {
            HostOs.Windows => new WindowsUserEnvironment(),
            HostOs.MacOS => new ProfileUserEnvironment(Path.Combine(home, ".zprofile")),
            _ => new EnvironmentDUserEnvironment(Path.Combine(
                Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } config &&
                Path.IsPathFullyQualified(config)
                    ? config
                    : Path.Combine(home, ".config"),
                "environment.d", "agents-tray.conf"))
        };
    }
}

/// <summary>The user's variables in the registry; .NET broadcasts the change, so Explorer and new terminals see it.</summary>
public sealed class WindowsUserEnvironment : IUserEnvironment
{
    public string Where => @"HKCU\Environment";

    public string? Get(string name)
    {
        return OperatingSystem.IsWindows()
            ? Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User)
            : null;
    }

    public void Set(string name, string? value)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("The user's registry variables exist on Windows only.");

        Environment.SetEnvironmentVariable(name, value, EnvironmentVariableTarget.User);
    }
}

/// <summary>A systemd environment.d file of the app's own (read at login by systemd-based desktops).</summary>
public sealed class EnvironmentDUserEnvironment(string path) : IUserEnvironment
{
    public string Where => path;

    public string? Get(string name)
    {
        return EnvironmentFiles.EnvironmentD.Get(VersionFiles.TryRead(path), name);
    }

    public void Set(string name, string? value)
    {
        var text = VersionFiles.TryRead(path);
        var updated = value is null
            ? EnvironmentFiles.EnvironmentD.Without(text, name)
            : EnvironmentFiles.EnvironmentD.With(text, name, value);
        if (updated.Length == 0)
        {
            SharedFile.TryDelete(path);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        SharedFile.WriteAllTextAtomic(path, updated);
    }
}

/// <summary>A marked block in a shell profile; the rest of the profile is left as it is.</summary>
public sealed class ProfileUserEnvironment(string path) : IUserEnvironment
{
    public string Where => path;

    public string? Get(string name)
    {
        return EnvironmentFiles.Profile.Get(VersionFiles.TryRead(path), name);
    }

    public void Set(string name, string? value)
    {
        var text = VersionFiles.TryRead(path);
        if (text is null && value is null) return;

        var updated = value is null
            ? EnvironmentFiles.Profile.Without(text, name)
            : EnvironmentFiles.Profile.With(text, name, value);
        SharedFile.WriteAllTextAtomic(path, updated);
    }
}