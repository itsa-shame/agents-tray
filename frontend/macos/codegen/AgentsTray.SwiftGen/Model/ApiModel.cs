namespace AgentsTray.SwiftGen.Model;

/// <summary>One area of the API (<c>ISessionsApi</c> → <c>sessions</c>) and its methods.</summary>
public sealed record ApiArea(string Name, string SwiftName, Type Source, IReadOnlyList<ApiMethod> Methods);

/// <summary>
///     A method: its wire name (<c>sessions.scan</c>), its Swift name, its named parameters and its result (null: none,
///     the answer is <c>null</c>).
/// </summary>
public sealed record ApiMethod(
    string WireName,
    string ConstantName,
    string SwiftName,
    IReadOnlyList<ApiParameter> Parameters,
    SwiftType? Result);

public sealed record ApiParameter(string Name, string WireName, SwiftType Type);

/// <summary>A notification the backend sends, with the model its parameters are.</summary>
public sealed record ApiNotification(string WireName, string ConstantName, SwiftType Parameters);

/// <summary>Everything the generator writes.</summary>
public sealed record ProtocolModel(
    int Version,
    string InstanceFolder,
    string SocketName,
    IReadOnlyList<(string Name, string Value)> MethodNames,
    IReadOnlyList<SwiftDecl> Declarations,
    IReadOnlyList<ApiArea> Areas,
    IReadOnlyList<ApiNotification> Notifications);
