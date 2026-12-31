using Traika.WinUI.Components.Card.Models;
using Traika.WinUI.Resources;

namespace Traika.WinUI.Components.Card.ViewModels;

public sealed record SessionItem(SessionRow Row, RowCommands Commands, Texts T);