using Pango;
using GtkLabelHandler = Microsoft.Maui.Platforms.Linux.Gtk4.Handlers.LabelHandler;
using Label = Gtk.Label;

namespace AgentsTray.App.Linux.Handlers;

/// <summary>
///     The GTK4 backend wraps every label and maps no LineBreakMode: a one-line label wrapped its last word when it was
///     drawn
///     wider than measured (a bold breadcrumb: "System / Settings"), and no label ever ended in "…", it was only clipped.
///     LineBreakMode and MaxLines are mapped here to the GTK label's wrap, wrap mode, ellipsizing and line count.
/// </summary>
internal static class LabelLineBreaks
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;

        _registered = true;
        GtkLabelHandler.Mapper.AppendToMapping(nameof(Microsoft.Maui.Controls.Label.LineBreakMode),
            (handler, label) => Apply(handler.PlatformView, label));
        GtkLabelHandler.Mapper.AppendToMapping(nameof(Microsoft.Maui.Controls.Label.MaxLines),
            (handler, label) => Apply(handler.PlatformView, label));
    }

    private static void Apply(Label? native, ILabel label)
    {
        if (native is null || label is not Microsoft.Maui.Controls.Label view) return;

        var mode = view.LineBreakMode;
        var wraps = mode is LineBreakMode.WordWrap or LineBreakMode.CharacterWrap;
        var ellipsize = mode switch
        {
            LineBreakMode.HeadTruncation => EllipsizeMode.Start,
            LineBreakMode.MiddleTruncation => EllipsizeMode.Middle,
            LineBreakMode.TailTruncation => EllipsizeMode.End,
            // A wrapping label with a line limit ends its last line in "…", as MAUI does elsewhere.
            _ when wraps && view.MaxLines > 0 => EllipsizeMode.End,
            _ => EllipsizeMode.None
        };

        native.SetWrap(wraps);
        native.SetWrapMode(mode == LineBreakMode.CharacterWrap ? WrapMode.Char : WrapMode.Word);
        native.SetEllipsize(ellipsize);
        native.SetLines(wraps && view.MaxLines > 0 ? view.MaxLines : -1);
    }
}