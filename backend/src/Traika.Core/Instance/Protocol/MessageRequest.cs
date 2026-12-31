namespace Traika.Core.Instance.Protocol;

internal sealed record MessageRequest(InstanceMessage Message) : InstanceRequest;
