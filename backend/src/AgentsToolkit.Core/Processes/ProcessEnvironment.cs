using System.Diagnostics;

namespace AgentsToolkit.Core.Processes;

public static class ProcessEnvironment
{
    /// <summary>Applies a spec's environment: a null value removes the variable.</summary>
    public static void Apply(ProcessStartInfo info, IReadOnlyDictionary<string, string?> environment)
    {
        foreach (var (name, value) in environment)
            if (value is null)
                info.Environment.Remove(name);
            else
                info.Environment[name] = value;
    }

    public static void Remove(ProcessStartInfo info, IEnumerable<string> names)
    {
        foreach (var name in names) info.Environment.Remove(name);
    }
}