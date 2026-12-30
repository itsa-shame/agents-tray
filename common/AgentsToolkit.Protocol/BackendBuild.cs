using System.Reflection;

namespace AgentsToolkit.Protocol;

/// <summary>
///     The build a client and a backend were made from: the protocol assembly's informational version (the product
///     version and the commit). A client that meets a backend of another build (left running across an update) has it
///     started again, so the app never talks to the code of an older one.
/// </summary>
public static class BackendBuild
{
    public static string Current { get; } =
        typeof(BackendBuild).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? typeof(BackendBuild).Assembly.GetName().Version?.ToString() ?? "?";
}
