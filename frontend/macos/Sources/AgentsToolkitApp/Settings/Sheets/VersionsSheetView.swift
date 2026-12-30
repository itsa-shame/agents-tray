import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// An Installations sheet (VersionsSheet): the first step picks what runs (an install's method, a switch's version with
/// the feed's state, or what removing the install does) with the command it runs; the second says what the scan found
/// once it shows the result. The picks are the settings' own.
struct VersionsSheetView: View {
    let sheet: VersionsSheet
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        let page = model.versions
        ScrollView {
            VStack(alignment: .leading, spacing: 8) {
                if sheet.isChoiceStep {
                    if !sheet.subject.isEmpty {
                        Text(sheet.subject).fixedSize(horizontal: false, vertical: true)
                            .control("versions-sheet-subject", text: sheet.subject)
                    }
                    switch sheet.kind {
                    case .install: install(page, texts)
                    case .switchVersion: switchVersion(page, texts)
                    case .uninstall:
                        if !page.uninstallHelp.isEmpty {
                            HelpText(id: "versions-uninstall-help", text: page.uninstallHelp)
                        }
                    }
                }
                if let done = sheet.doneText { HelpText(id: "versions-sheet-done", text: done, color: .green) }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    @ViewBuilder private func install(_ page: VersionsPageModel, _ texts: Texts) -> some View {
        HStack {
            Text(texts.installField)
            ChoiceSelect(id: "versions-install-method",
                         options: page.installOptions.map { (wireName($0.method.rawValue), $0.text) },
                         selected: page.installMethod.map { wireName($0.rawValue) }) { value in
                if let method = InstallMethod.allCases.first(where: { wireName($0.rawValue) == value }) {
                    model.chooseInstallMethod(method)
                }
            }
        }
        if !page.installHelp.isEmpty { HelpText(id: "versions-install-help", text: page.installHelp) }
    }

    @ViewBuilder private func switchVersion(_ page: VersionsPageModel, _ texts: Texts) -> some View {
        Text(texts.switchField)
        ChoiceSelect(id: "versions-target", options: page.choices.map { ($0.version, $0.text) },
                     selected: page.target) { model.chooseTarget($0) }
        if !page.feedStatus.isEmpty {
            HelpText(id: "versions-feed-status", text: page.feedStatus, color: page.isFeedError ? .red : .secondary)
        }
        if !page.switchHelp.isEmpty { HelpText(id: "versions-switch-help", text: page.switchHelp) }
        if page.showStillUpdating {
            HelpText(id: "versions-still-updating", text: texts.switchStillUpdating, color: .orange)
        }
    }
}
