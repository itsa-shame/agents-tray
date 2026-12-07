using AgentsTray.SwiftGen.Model;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>
///     Writes the protocol's constants and method names (<c>BackendProtocol.swift</c>), the typed API over an
///     <c>RpcCalling</c> channel, one struct per area (<c>BackendAPI.swift</c>), and the notifications.
/// </summary>
public static class ApiEmitter
{
    public static string Constants(ProtocolModel model)
    {
        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line();
        writer.Line("/// The protocol's version, the backend's folder in the data folder and its socket there.");
        writer.Block("public enum BackendProtocol", () =>
        {
            writer.Line($"public static let version = {model.Version}");
            writer.Line($"public static let instanceFolder = \"{model.InstanceFolder}\"");
            writer.Line($"public static let socketName = \"{model.SocketName}\"");
        });
        writer.Line();
        writer.Line("/// Every method and notification name (C#'s BackendProtocol).");
        writer.Block("public enum BackendMethod", () =>
        {
            foreach (var (name, value) in model.MethodNames) writer.Line($"public static let {name} = \"{value}\"");
        });
        return writer.ToString();
    }

    public static string Api(ProtocolModel model)
    {
        var writer = new SwiftWriter().Line(SwiftWriter.Header).Line().Line("import Foundation").Line();
        writer.Line("/// The backend's API: one struct per area, each method one call on the channel.");
        writer.Block("public struct BackendAPI: Sendable", () =>
        {
            foreach (var area in model.Areas) writer.Line($"public let {area.Name}: {area.SwiftName}API");
            writer.Line();
            writer.Block("public init(rpc: any RpcCalling)", () =>
            {
                foreach (var area in model.Areas) writer.Line($"{area.Name} = {area.SwiftName}API(rpc: rpc)");
            });
        });
        foreach (var area in model.Areas)
        {
            writer.Line();
            WriteArea(writer, area);
        }

        foreach (var method in model.Areas.SelectMany(area => area.Methods).Where(HasParamsStruct))
        {
            writer.Line();
            WriteParams(writer, method);
        }

        writer.Line();
        WriteNotifications(writer, model.Notifications);
        return writer.ToString();
    }

    private static void WriteArea(SwiftWriter writer, ApiArea area)
    {
        writer.Line($"/// {area.Source.FullName}");
        writer.Block($"public struct {area.SwiftName}API: Sendable", () =>
        {
            writer.Line("private let rpc: any RpcCalling");
            writer.Line();
            writer.Block("public init(rpc: any RpcCalling)", () => writer.Line("self.rpc = rpc"));
            foreach (var method in area.Methods)
            {
                writer.Line();
                WriteMethod(writer, method);
            }
        });
    }

    private static void WriteMethod(SwiftWriter writer, ApiMethod method)
    {
        var whole = method.Parameters is [{ WireName: "" }];
        var signature = string.Join(", ", method.Parameters.Select(parameter =>
            (whole ? "_ " : "") + $"{parameter.Name}: {parameter.Type.Render()}"));
        var result = method.Result is null ? "" : " -> " + method.Result.Render();
        var parameters = method.Parameters switch
        {
            [] => "nil",
            [{ WireName: "" } only] => only.Name,
            _ => $"{ParamsName(method)}({string.Join(", ", method.Parameters.Select(p => $"{p.Name}: {p.Name}"))})"
        };
        var call = method.Result is null ? "perform" : "call";
        writer.Line($"/// {method.WireName}");
        writer.Block($"public func {method.SwiftName}({signature}) async throws{result}",
            () => writer.Line($"try await rpc.{call}(BackendMethod.{method.ConstantName}, params: {parameters})"));
    }

    private static bool HasParamsStruct(ApiMethod method)
    {
        return method.Parameters.Count > 0 && method.Parameters is not [{ WireName: "" }];
    }

    private static string ParamsName(ApiMethod method)
    {
        var words = method.WireName.Split('.');
        return string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word[1..])) + "Params";
    }

    private static void WriteParams(SwiftWriter writer, ApiMethod method)
    {
        writer.Block($"private struct {ParamsName(method)}: Encodable, Sendable", () =>
        {
            foreach (var parameter in method.Parameters) writer.Line($"let {parameter.Name}: {parameter.Type.Render()}");
            writer.Line();
            writer.Block("enum CodingKeys: String, CodingKey", () =>
            {
                foreach (var parameter in method.Parameters)
                    writer.Line(parameter.Name.Trim('`') == parameter.WireName
                        ? $"case {parameter.Name}"
                        : $"case {parameter.Name} = \"{parameter.WireName}\"");
            });
        });
    }

    private static void WriteNotifications(SwiftWriter writer, IReadOnlyList<ApiNotification> notifications)
    {
        writer.Line("/// What the backend sends without being asked.");
        writer.Block("public enum BackendNotification: Sendable", () =>
        {
            foreach (var notification in notifications)
                writer.Line($"case {notification.ConstantName}({notification.Parameters.Render()})");
            writer.Line();
            writer.Line("/// The notification a message is, read from its line; nil for a method this client does not know.");
            writer.Block("public static func decode(method: String, line: Data, using decoder: JSONDecoder) throws -> Self?",
                () =>
                {
                    writer.Line("switch method {");
                    foreach (var notification in notifications)
                    {
                        writer.Line($"case BackendMethod.{notification.ConstantName}:");
                        writer.Line($"    return .{notification.ConstantName}(try decoder.decode(" +
                                    $"RpcParamsEnvelope<{notification.Parameters.Render()}>.self, from: line).params)");
                    }

                    writer.Line("default:");
                    writer.Line("    return nil");
                    writer.Line("}");
                });
        });
    }
}
