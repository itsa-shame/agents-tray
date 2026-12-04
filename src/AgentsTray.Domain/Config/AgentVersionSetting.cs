using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Config;

/// <summary>One agent's entry of <see cref="AgentVersionPrefs" />: the install the tray runs and the frozen version.</summary>
public sealed record AgentVersionSetting(AgentKind Agent, AgentVersionPref Pref);
