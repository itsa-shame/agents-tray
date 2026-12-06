using AgentsTray.UI.Components.Card.Models;
using AgentsTray.UI.Resources;

namespace AgentsTray.UI.Components.Card.ViewModels;

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);