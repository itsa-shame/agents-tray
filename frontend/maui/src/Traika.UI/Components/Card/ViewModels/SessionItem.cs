using Traika.UI.Components.Card.Models;
using Traika.UI.Resources;

namespace Traika.UI.Components.Card.ViewModels;

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);