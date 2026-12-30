import AgentsToolkitProtocol
import Foundation

/// A made-up shared toolkit for the screenshots (docs/shared-toolkit/PLAN.md): the demo backend keeps none, so the
/// Toolkit page is shown these facts over the demo's subscriptions (the Windows client's DemoToolkit).
enum DemoToolkit {
    /// Enabled over the four subscriptions, one of them with an entry not written, a skill that differs between two.
    static func on(now: Date) -> ToolkitInfo {
        let header = "---\nname: review\ndescription: Review a change before it is merged\n---\n\n"
        return ToolkitInfo(
            enabled: true,
            counts: [ToolkitCount(kind: .skills, count: 6), ToolkitCount(kind: .rules, count: 3),
                     ToolkitCount(kind: .agents, count: 2), ToolkitCount(kind: .servers, count: 4)],
            folders: [ToolkitFolderInfo(folder: "local/main", accountId: "main"),
                      ToolkitFolderInfo(folder: "local/work", accountId: "work"),
                      ToolkitFolderInfo(folder: "local/codex", accountId: "codex"),
                      ToolkitFolderInfo(folder: "local/antigravity", accountId: "antigravity", failed: 1)],
            conflicts: [ToolkitConflictInfo(
                id: "skills/review",
                variants: [ToolkitVariantInfo(id: "a", folders: ["local/main", "local/work"],
                                              text: header + "Read the diff, then the tests. Name each problem with its file and line."),
                           ToolkitVariantInfo(id: "b", folders: ["local/codex"],
                                              text: header + "Read every changed file in full. List the problems by severity.")],
                kind: .skills, name: "review")],
            lastPass: now.addingTimeInterval(-120))
    }
}
