namespace AgentsToolkit.Core.Services.Installations.Freeze;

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