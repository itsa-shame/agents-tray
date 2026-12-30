// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Agents.AgentKind
public enum AgentKind: String, WireEnum {
    case claude
    case codex
    case antigravity
}
