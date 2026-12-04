using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Instance.Protocol;

internal sealed record LaunchSettingsRequest(LaunchQuery Query) : InstanceRequest;
