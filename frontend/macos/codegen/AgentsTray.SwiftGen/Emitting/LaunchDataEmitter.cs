using System.Reflection;
using System.Text;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Configurations;
using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>
///     Writes <c>LaunchData</c>: what Domain knows of the agents' command lines and the launch presets — each agent's
///     documented flags (kind, choices, dangerous), its documented environment variables, the flags and variables a
///     configuration may not hold, and the ready-made configurations — so the Swift configuration editor checks the same
///     rules (C#'s KnownFlags, LaunchPresets).
/// </summary>
public static class LaunchDataEmitter
{
    public static string Write()
    {
        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line();
        writer.Line("import AgentsTrayProtocol");
        writer.Line();
        writer.Line("/// The agents' documented flags and variables, the reserved ones, and the launch presets.");
        writer.Block("public enum LaunchData", () =>
        {
            writer.Block("public static func flags(_ agent: AgentKind) -> [FlagSpec]", () =>
            {
                writer.Line("switch agent {");
                foreach (var agent in AgentKinds.All)
                {
                    writer.Line($"case .{SwiftNames.Camel(agent.ToString())}:");
                    writer.Line("    return [");
                    foreach (var flag in KnownFlags.For(agent))
                    {
                        var choices = string.Join(", ", flag.Choices.Select(Quote));
                        writer.Line($"        FlagSpec(flag: {Quote(flag.Flag)}, kind: .{SwiftNames.Camel(flag.Kind.ToString())}, " +
                                    $"choices: [{choices}], dangerous: {(flag.Dangerous ? "true" : "false")}),");
                    }

                    writer.Line("    ]");
                }

                writer.Line("}");
            });
            writer.Line();
            writer.Block("public static func environment(_ agent: AgentKind) -> [String]", () =>
            {
                writer.Line("switch agent {");
                foreach (var agent in AgentKinds.All)
                    writer.Line($"case .{SwiftNames.Camel(agent.ToString())}: " +
                                $"return [{string.Join(", ", KnownFlags.EnvironmentFor(agent).Select(spec => Quote(spec.Name)))}]");
                writer.Line("}");
            });
            writer.Line();
            WriteReserved(writer);
            writer.Line();
            WritePresets(writer);
        });
        return writer.ToString();
    }

    private static void WriteReserved(SwiftWriter writer)
    {
        var flags = (IReadOnlyDictionary<AgentKind, HashSet<string>>)Private("ReservedFlags");
        var variables = (HashSet<string>)Private("ReservedVariables");
        writer.Line("/// Flags a configuration may not hold (the tray sets them, or they make no sense for a session it starts).");
        writer.Block("public static func reservedFlags(_ agent: AgentKind) -> Set<String>", () =>
        {
            writer.Line("switch agent {");
            foreach (var agent in AgentKinds.All)
            {
                IEnumerable<string> set = flags.TryGetValue(agent, out var found)
                    ? found.OrderBy(flag => flag, StringComparer.Ordinal)
                    : [];
                writer.Line($"case .{SwiftNames.Camel(agent.ToString())}: return [{string.Join(", ", set.Select(Quote))}]");
            }

            writer.Line("}");
        });
        writer.Line();
        writer.Line("/// Variables a configuration may not set (compared without case).");
        writer.Line($"public static let reservedVariables: Set<String> = [{string.Join(", ", variables.OrderBy(name => name, StringComparer.Ordinal).Select(name => Quote(name.ToUpperInvariant())))}]");
    }

    private static void WritePresets(SwiftWriter writer)
    {
        writer.Line("/// The ready-made configurations each agent starts with (none of them the default).");
        writer.Block("public static func presets(_ agent: AgentKind) -> [LaunchConfig]", () =>
        {
            writer.Line("switch agent {");
            foreach (var agent in AgentKinds.All)
            {
                writer.Line($"case .{SwiftNames.Camel(agent.ToString())}:");
                writer.Line("    return [");
                foreach (var preset in LaunchPresets.For(agent)) writer.Line($"        {Config(preset)},");
                writer.Line("    ]");
            }

            writer.Line("}");
        });
    }

    private static string Config(LaunchConfig config)
    {
        var arguments = string.Join(", ", config.Arguments.Select(argument =>
            $"LaunchArgument(flag: {Quote(argument.Flag)}, value: {(argument.Value is null ? "nil" : Quote(argument.Value))})"));
        var environment = string.Join(", ", config.Environment.Select(variable =>
            $"EnvVariable(name: {Quote(variable.Name)}, value: {Quote(variable.Value)})"));
        return $"LaunchConfig(id: {Quote(config.Id)}, name: {Quote(config.Name)}, arguments: [{arguments}], environment: [{environment}])";
    }

    private static object Private(string name)
    {
        return typeof(KnownFlags).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
               ?? throw new InvalidOperationException($"KnownFlags.{name} is gone; update the generator.");
    }

    private static string Quote(string text)
    {
        var escaped = new StringBuilder();
        foreach (var character in text)
            escaped.Append(character switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                _ => character.ToString()
            });
        return "\"" + escaped + "\"";
    }
}
