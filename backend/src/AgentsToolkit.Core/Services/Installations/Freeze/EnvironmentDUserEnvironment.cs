using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Installations.Scan;

namespace AgentsToolkit.Core.Services.Installations.Freeze;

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