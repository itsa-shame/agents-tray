import AgentsToolkitPresentation
import SwiftUI

/// A subscription's browser profile (docs/chrome-profiles/PLAN.md): the select of the browsers' profiles, Open browser
/// (where the page has it), New profile, the note when no browser was found and what the profile does for the agent. The
/// Subscriptions page's section and the Add subscription window's last step both show it; `prefix` names its controls
/// (`<prefix>-browser-profile`, `<prefix>-open-browser`, `<prefix>-new-browser-profile`, `<prefix>-no-browsers`,
/// `<prefix>-browser-help`).
struct BrowserProfileRow: View {
    let prefix: String
    let texts: Texts
    let options: [BrowserOption]
    let selected: String
    let help: String
    let hasNoBrowsers: Bool
    let canCreate: Bool
    /// Open browser: nil where the page has none; the closure is called when the profile can be opened.
    var open: (canOpen: Bool, run: @MainActor () -> Void)?
    let choose: @MainActor (String) -> Void
    let create: @MainActor () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack {
                Text(texts.browserProfileField)
                ChoiceSelect(id: "\(prefix)-browser-profile", options: options.map { ($0.value, $0.text) },
                             selected: selected, choose: choose)
                if let open {
                    Button(texts.openBrowser, action: open.run).disabled(!open.canOpen)
                        .control("\(prefix)-open-browser", text: texts.openBrowser, enabled: open.canOpen,
                                 actions: ControlActions(click: open.run))
                }
                Button(texts.newBrowserProfile, action: create).disabled(!canCreate)
                    .control("\(prefix)-new-browser-profile", text: texts.newBrowserProfile, enabled: canCreate,
                             actions: ControlActions(click: create))
            }
            if hasNoBrowsers { HelpText(id: "\(prefix)-no-browsers", text: texts.noBrowsers, color: .orange) }
            HelpText(id: "\(prefix)-browser-help", text: help)
        }
    }
}
