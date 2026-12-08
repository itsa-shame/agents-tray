namespace AgentsTray.Domain.Launch.Methods;

/// <summary>
///     An IDE launch no helper picked up in time (<c>launch.helperSilent</c>): the IDE opened the folder, the agent did
///     not start (the helper disabled, the IDE not restarted after the plugin went in, another window of the folder).
/// </summary>
public sealed record HelperSilence(string AppId, string Folder);
