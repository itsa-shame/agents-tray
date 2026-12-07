using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Card.ViewModels;

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);