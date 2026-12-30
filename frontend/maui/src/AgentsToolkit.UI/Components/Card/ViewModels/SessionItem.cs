using AgentsToolkit.UI.Components.Card.Models;
using AgentsToolkit.UI.Resources;

namespace AgentsToolkit.UI.Components.Card.ViewModels;

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);