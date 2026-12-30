import AgentsToolkitProtocol
import Foundation

/// An install to start: the methods offered, the picked one, whether it can run, and what it runs or why not.
public struct InstallPick: Sendable {
    public var options: [(method: InstallMethod, text: String)] = []
    public var method: InstallMethod?
    public var canInstall = false
    public var help = ""

    public static let none = InstallPick()
}

/// Installing an agent that a machine lacks (Settings › Installations, the Add subscription window): the methods to
/// install it with (its own installer first, marked as recommended), the picked one (else the first), and the line under
/// them: the command it runs in a terminal, or why it cannot. The Windows client's InstallPicks.
public enum InstallPicks {
    /// - Parameters:
    ///   - methods: the methods the backend offers; nil while it has not said.
    ///   - choice: the method the person picked; nil for none yet.
    ///   - plan: a method's plan once the backend made it; nil while it is on its way.
    public static func pick(_ methods: [InstallMethod]?, choice: InstallMethod?, plan: ((InstallMethod) -> SwitchPlan?)?,
                            texts t: Texts) -> InstallPick
    {
        guard let methods, !methods.isEmpty, let plan else { return .none }
        var pick = InstallPick()
        pick.options = methods.enumerated().map { index, method in
            (method, index == 0 ? Texts.format(t.installRecommended, t.methodName(method)) : t.methodName(method))
        }
        let picked = choice.flatMap { methods.contains($0) ? $0 : nil } ?? methods[0]
        pick.method = picked
        switch plan(picked) {
        case .run(let run)?:
            pick.canInstall = true
            pick.help = Texts.format(t.installCommandHelp, run.display)
        case .unsupported(let blocked)?:
            pick.help = t.switchBlockText(blocked.reason, blocked.tool)
        default:
            break
        }
        return pick
    }
}
