using AgentsTray.Core.Design;
using AgentsTray.Core.Presentation;
using Microsoft.Maui.Controls.Shapes;

namespace AgentsTray.UI.Design;

/// <summary>Stroke icons on a 12×12 grid (drawn by the Glyph style) and the robot mark; geometry is built fresh per use.</summary>
public static class Icons
{
    public const string Plus = "M6,1.5 L6,10.5 M1.5,6 L10.5,6";

    /// <summary>A check mark (a ticked check box).</summary>
    public const string Check = "M2.5,6.2 L5,8.7 L9.5,3.3";

    /// <summary>Lines with a dot each: show the subscriptions as a list.</summary>
    public const string List = "M1.5,3 L2,3 M4,3 L10.5,3 M1.5,6 L2,6 M4,6 L10.5,6 M1.5,9 L2,9 M4,9 L10.5,9";

    /// <summary>Four squares: show the subscriptions as tiles.</summary>
    public const string Tiles =
        "M1.5,1.5 L5,1.5 L5,5 L1.5,5 Z M7,1.5 L10.5,1.5 L10.5,5 L7,5 Z M1.5,7 L5,7 L5,10.5 L1.5,10.5 Z M7,7 L10.5,7 L10.5,10.5 L7,10.5 Z";

    /// <summary>Two rows of small squares: show the subscriptions as icons.</summary>
    public const string SmallIcons =
        "M1.5,2.5 L3.5,2.5 L3.5,4.5 L1.5,4.5 Z M5,2.5 L7,2.5 L7,4.5 L5,4.5 Z M8.5,2.5 L10.5,2.5 L10.5,4.5 L8.5,4.5 Z " +
        "M1.5,7.5 L3.5,7.5 L3.5,9.5 L1.5,9.5 Z M5,7.5 L7,7.5 L7,9.5 L5,9.5 Z M8.5,7.5 L10.5,7.5 L10.5,9.5 L8.5,9.5 Z";

    public const string Minus = "M1.5,6 L10.5,6";

    /// <summary>Two chevrons apart (expand all) and toward each other (collapse all).</summary>
    public const string ExpandAll = "M3,4.5 L6,1.5 L9,4.5 M3,7.5 L6,10.5 L9,7.5";

    public const string CollapseAll = "M3,1.5 L6,4.5 L9,1.5 M3,10.5 L6,7.5 L9,10.5";
    public const string ChevronDown = "M2.5,4.5 L6,8 L9.5,4.5";
    public const string ChevronRight = "M4.5,2.5 L8,6 L4.5,9.5";
    public const string ChevronLeft = "M7.5,2.5 L4,6 L7.5,9.5";
    public const string ArrowLeft = "M10.5,6 L1.5,6 M5,2.5 L1.5,6 L5,9.5";
    public const string ArrowRight = "M1.5,6 L10.5,6 M7,2.5 L10.5,6 L7,9.5";
    public const string ArrowUp = "M6,10.5 L6,1.5 M2.5,5 L6,1.5 L9.5,5";
    public const string ArrowDown = "M6,1.5 L6,10.5 M2.5,7 L6,10.5 L9.5,7";

    /// <summary>Two sliders (a launch configuration).</summary>
    public const string Config = "M1.5,3.5 L10.5,3.5 M1.5,8.5 L10.5,8.5 M4,1.5 L4,5.5 M8,6.5 L8,10.5";

    /// <summary>Two overlapping sheets (copy).</summary>
    public const string Copy = "M4,4 L10.5,4 L10.5,10.5 L4,10.5 Z M1.5,8 L1.5,1.5 L8,1.5";

    public const string Delete =
        "M1.5,3 L10.5,3 M4.5,3 L4.5,1.5 L7.5,1.5 L7.5,3 M2.5,3 L3,10.5 L9,10.5 L9.5,3 M5,5 L5,8.5 M7,5 L7,8.5";

    public const string Window = "M1.5,2 L10.5,2 L10.5,10 L1.5,10 Z M1.5,4.5 L10.5,4.5";
    public const string Folder = "M1,2.5 L4.5,2.5 L5.5,3.8 L11,3.8 L11,10 L1,10 Z";
    public const string Stop = "M3,3 L9,3 L9,9 L3,9 Z";

    /// <summary>A play triangle: resume a finished session.</summary>
    public const string Resume = "M3.5,2 L10,6 L3.5,10 Z";

    /// <summary>A bar and a play triangle: carry on with a finished session (the card's Recent rows).</summary>
    public const string ResumeBar = "M2.5,2.5 L2.5,9.5 M5,2 L10.5,6 L5,10 Z";

    public const string History = "M1.5,6 A4.5,4.5 0 1 1 10.5,6 A4.5,4.5 0 1 1 1.5,6 Z M6,3.5 L6,6.2 L7.8,7.4";
    public const string Search = "M1.5,5 A3.5,3.5 0 1 1 8.5,5 A3.5,3.5 0 1 1 1.5,5 Z M7.6,7.6 L10.5,10.5";
    public const string Close = "M2.5,2.5 L9.5,9.5 M9.5,2.5 L2.5,9.5";
    public const string Pin = "M4,1.5 L8,1.5 M5,1.5 L5,5 L3,7 L9,7 L7,5 L7,1.5 M6,7 L6,10.5";

    /// <summary>
    ///     A circular arrow (scan again). The arc ends exactly on its circle, so its curves (<see cref="Parse" />) close
    ///     up.
    /// </summary>
    public const string Refresh = "M10.5,6 A4.5,4.5 0 1 1 9.18,2.82 M9.18,0.6 L9.18,2.82 L6.96,2.82";

    /// <summary>A pencil (rename).</summary>
    public const string Rename = "M8,1.5 L10.5,4 L4,10.5 L1.5,10.5 L1.5,8 Z M6.75,2.75 L9.25,5.25";

    /// <summary>A robot face (the settings' agents page).</summary>
    public const string Agent =
        "M2.5,4 L9.5,4 L9.5,10 L2.5,10 Z M6,4 L6,2 M4.5,6.5 L4.7,6.5 M7.3,6.5 L7.5,6.5 M4.5,8.3 L7.5,8.3";

    /// <summary>A console window with a prompt.</summary>
    public const string Terminal =
        "M1.5,2 L10.5,2 L10.5,10 L1.5,10 Z M3.5,4.75 L5.25,6.25 L3.5,7.75 M6.5,7.75 L8.5,7.75";

    /// <summary>A keyboard: keys and a space bar.</summary>
    public const string Keyboard =
        "M1,3 L11,3 L11,9 L1,9 Z M3,5 L3.2,5 M5,5 L5.2,5 M7,5 L7.2,5 M9,5 L9.2,5 M3.5,7 L8.5,7";

    /// <summary>A cog with eight teeth around a ring (settings).</summary>
    public const string Settings =
        "M4.97,0.70 L7.03,0.70 L7.13,2.06 L7.99,2.41 L9.02,1.52 L10.48,2.98 L9.59,4.01 L9.94,4.87 L11.30,4.97 L11.30,7.03 " +
        "L9.94,7.13 L9.59,7.99 L10.48,9.02 L9.02,10.48 L7.99,9.59 L7.13,9.94 L7.03,11.30 L4.97,11.30 L4.87,9.94 L4.01,9.59 " +
        "L2.98,10.48 L1.52,9.02 L2.41,7.99 L2.06,7.13 L0.70,7.03 L0.70,4.97 L2.06,4.87 L2.41,4.01 L1.52,2.98 L2.98,1.52 " +
        "L4.01,2.41 L4.87,2.06 Z M4.3,6 A1.7,1.7 0 1 1 7.7,6 A1.7,1.7 0 1 1 4.3,6 Z";

    /// <summary>
    ///     Whether the backend fits a path into its box by the shape's Aspect. The GTK backend ignores Aspect and draws a path
    ///     at its own coordinates (a 24-point mark in a 16 px box showed its top left corner), so there <see cref="Fitted" />
    ///     fits the path itself and the shape keeps Stretch.None.
    /// </summary>
    public static bool BackendStretches { get; } = !OperatingSystem.IsLinux();

    /// <summary>The Aspect a shape that fills its box takes: Uniform, or None where <see cref="Fitted" /> did the fitting.</summary>
    public static Stretch FillAspect => BackendStretches ? Stretch.Uniform : Stretch.None;

    /// <summary>The icon of a subscription view (the view button shows the current one).</summary>
    public static string ForView(TileMode view)
    {
        return view switch
        {
            TileMode.TwoRows => SmallIcons,
            TileMode.List => List,
            _ => Tiles
        };
    }

    /// <summary>
    ///     Path data as geometry, its arcs turned into cubic curves first (<see cref="SvgPathData.SimplifyXaml" />): the GTK
    ///     backend draws an arc as a straight line, and MAUI on Windows breaks on an arc whose radius is a hair short.
    /// </summary>
    public static Geometry Parse(string data)
    {
        return (Geometry)new PathGeometryConverter().ConvertFromInvariantString(SvgPathData.SimplifyXaml(data))!;
    }

    /// <summary>Geometry for a <paramref name="size" /> square: as drawn where the shape's Aspect fits it, else fitted here.</summary>
    public static Geometry Fitted(string data, double size)
    {
        return Parse(BackendStretches ? data : SvgPathData.FitXaml(data, size));
    }

    /// <summary>The robot head from Core, so the card and the tray icon draw the same shape.</summary>
    public static Geometry Mark(double size)
    {
        return Fitted(RobotMark.PathData, size);
    }
}