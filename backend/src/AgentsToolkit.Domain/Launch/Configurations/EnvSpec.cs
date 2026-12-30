
namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>An environment variable of an agent the page offers, from its documentation.</summary>
public sealed record EnvSpec(string Name)
{
    public string HelpKey => "Env" + KnownFlags.Pascal(Name);
}