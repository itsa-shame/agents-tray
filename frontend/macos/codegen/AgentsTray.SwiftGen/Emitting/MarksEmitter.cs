using System.Globalization;
using AgentsTray.Domain.Agents;
using AgentsTray.UI.Design;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>
///     Writes <c>Marks</c>: the app's robot (16×16) and each agent's mark (24×24) as absolute M L C Z path data, the arcs
///     already turned into cubic curves (<see cref="SvgPathData" />), with Claude's own colour; the Swift side only parses
///     those four commands.
/// </summary>
public static class MarksEmitter
{
    public static string Write()
    {
        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line();
        writer.Line("import AgentsTrayProtocol");
        writer.Line();
        writer.Line("/// The app's and the agents' marks as path data (absolute M, L, C, Z) in their design boxes.");
        writer.Block("public enum Marks", () =>
        {
            writer.Line($"public static let robotSize = {Number(RobotMark.DesignSize)}");
            writer.Line($"public static let agentSize = 24.0");
            writer.Line();
            writer.Line("/// The robot head with big antennas: the head and antennas clockwise, the eyes against them (holes).");
            writer.Line($"public static let robot = \"{SvgPathData.SimplifyXaml(RobotMark.PathData).Replace("F1 ", "")}\"");
            writer.Line();
            writer.Line("/// An agent's mark, and its own colour (nil: the text colour).");
            writer.Block("public static func agent(_ agent: AgentKind) -> (path: String, brand: (red: Int, green: Int, blue: Int)?)",
                () =>
                {
                    writer.Line("switch agent {");
                    foreach (var agent in AgentKinds.All)
                    {
                        var mark = AgentMarks.For(agent);
                        var brand = mark.Brand is { } color ? $"({color.R}, {color.G}, {color.B})" : "nil";
                        writer.Line($"case .{Naming.SwiftNames.Camel(agent.ToString())}:");
                        writer.Line($"    return (\"{mark.PathData}\", {brand})");
                    }

                    writer.Line("}");
                });
        });
        return writer.ToString();
    }

    private static string Number(double value)
    {
        return value.ToString("0.0###", CultureInfo.InvariantCulture);
    }
}
