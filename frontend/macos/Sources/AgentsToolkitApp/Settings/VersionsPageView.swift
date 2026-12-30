import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The Installations page: the agent, its installs (the tray's radio, method, version, path) with Install… /
/// Switch version… / Uninstall… (each a sheet, VersionsSheetView), and the updates' freeze with a drift warning.
struct VersionsPageView: View {
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        let page = model.versions
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.installsFieldText, id: "versions-installs-field",
                        isMatch: model.isHit(SettingsKey.installs))
            MachineSelect(id: "versions-machine", noteId: "versions-machine-note", model: model,
                          selected: model.selectedVersionMachine, note: model.versionsMachineNote) {
                model.chooseVersionMachine($0)
            }
            HStack {
                Text(texts.agentField)
                ChoiceSelect(id: "versions-agent",
                             options: model.versionAgentOptions.map { (wireName($0.agent.rawValue), $0.text) },
                             selected: wireName(model.shownVersionAgent.rawValue)) { value in
                    if let agent = AgentKind(rawValue: value.lowercased()) { model.chooseVersionAgent(agent) }
                }
                ToolbarButton(id: "versions-rescan", symbol: "arrow.clockwise", tip: texts.rescanTip) { model.rescan() }
            }
            HStack(spacing: 12) {
                SheetLink(id: "versions-install", text: texts.installButton, enabled: model.canOpenInstall) {
                    model.openInstall()
                }
                SheetLink(id: "versions-switch", text: texts.switchVersionButton, enabled: model.canOpenInstallActions) {
                    model.openSwitch()
                }
                SheetLink(id: "versions-uninstall", text: texts.uninstallButton, enabled: model.canOpenInstallActions) {
                    model.openUninstall()
                }
            }
            installsTable(page, texts)
            HelpText(id: "versions-installs-help", text: texts.installsHelp)
            Divider().padding(.vertical, 4)
            PageHeading(text: texts.updatesTitle, id: "versions-updates-title", isMatch: model.isHit(SettingsKey.freeze))
            CheckChoice(id: "versions-freeze", text: texts.freezeUpdates, isChecked: page.freezeChecked,
                        enabled: page.canFreeze) { model.toggleFreeze() }
            if !page.freezeHelp.isEmpty {
                HelpText(id: "versions-freeze-help", text: page.freezeHelp).help(page.freezePlaces)
            }
            if !page.updatesNote.isEmpty { HelpText(id: "versions-updates-note", text: page.updatesNote) }
            if !page.driftText.isEmpty { drift(page) }
        }
    }

    private func installsTable(_ page: VersionsPageModel, _ texts: Texts) -> some View {
        VStack(spacing: 0) {
            HStack {
                Text(texts.columnTray).frame(width: 40, alignment: .leading)
                Text(texts.columnMethod).frame(width: 110, alignment: .leading)
                Text(texts.columnVersion).frame(width: 90, alignment: .leading)
                Text(texts.columnPath).frame(maxWidth: .infinity, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            if !page.hasInstalls {
                Text(texts.agentNotInstalled).foregroundStyle(.secondary).padding(8)
                    .control("versions-not-installed", text: texts.agentNotInstalled)
            }
            ForEach(page.lines, id: \.executable) { line in
                HStack {
                    Button { model.chooseInstall(line.executable) } label: {
                        Image(systemName: line.isTray ? "largecircle.fill.circle" : "circle")
                            .foregroundStyle(line.isTray ? Color.accentColor : .secondary)
                    }
                    .buttonStyle(.plain).frame(width: 40, alignment: .leading)
                    .control("tray", state: ["isChecked": .bool(line.isTray)],
                             actions: ControlActions(click: { model.chooseInstall(line.executable) }))
                    Text(line.method).frame(width: 110, alignment: .leading).control("method", text: line.method)
                    Text(line.version).frame(width: 90, alignment: .leading).control("version", text: line.version)
                    HStack(spacing: 4) {
                        Text(line.executable).lineLimit(1).truncationMode(.middle)
                        if line.isOnPath { Text(texts.onPathMark).font(.caption).foregroundStyle(.secondary) }
                    }
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .contentShape(Rectangle())
                    .onTapGesture { model.selectInstall(line.executable) }
                    .control("path", text: line.executable, actions: ControlActions(click: { model.selectInstall(line.executable) }))
                }
                .padding(.horizontal, 6).padding(.vertical, 3)
                .background(line.isSelected ? Color.accentColor.opacity(0.15) : .clear)
                .control("install:\(line.executable)", text: line.executable,
                         model: ["Executable": .string(line.executable), "Method": .string(line.method),
                                 "Version": .string(line.version), "IsTray": .bool(line.isTray),
                                 "IsOnPath": .bool(line.isOnPath), "IsSelected": .bool(line.isSelected)])
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("versions-installs")
    }

    private func drift(_ page: VersionsPageModel) -> some View {
        VStack(alignment: .leading, spacing: 6) {
            HelpText(id: "versions-drift-text", text: page.driftText, color: .orange)
            HStack {
                Button(page.switchBackText) { model.switchBack() }.disabled(!page.canSwitchBack)
                    .control("versions-switch-back", text: page.switchBackText, enabled: page.canSwitchBack, actions: ControlActions(click: { model.switchBack() }))
                Button(page.keepText) { model.keepVersion() }
                    .control("versions-keep", text: page.keepText, actions: ControlActions(click: { model.keepVersion() }))
            }
        }
        .padding(8)
        .background(Color.orange.opacity(0.1), in: RoundedRectangle(cornerRadius: 6))
        .control("versions-drift")
    }
}

/// A table toolbar's text button that opens a sheet: link-styled, greyed while it cannot.
struct SheetLink: View {
    let id: String
    let text: String
    var enabled = true
    let action: @MainActor () -> Void

    var body: some View {
        Button(text, action: action).buttonStyle(.link).disabled(!enabled)
            .control(id, text: text, enabled: enabled, actions: ControlActions(click: action))
    }
}
