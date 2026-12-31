using Traika.Core.IO;
using Traika.Core.Services.Installations.Scan;

namespace Traika.Core.Services.Installations.Freeze;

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