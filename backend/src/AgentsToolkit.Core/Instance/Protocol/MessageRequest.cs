namespace AgentsToolkit.Core.Instance.Protocol;

internal sealed record MessageRequest(InstanceMessage Message) : InstanceRequest;
