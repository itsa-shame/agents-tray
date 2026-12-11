import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The Installations page: the agent, its installs (the tray's radio, method, version, path), uninstall, install for
/// an agent without installs, switch to a version, and the updates' freeze with a drift warning.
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
            installsTable(page, texts)
            HelpText(id: "versions-installs-help", text: texts.installsHelp)
            if page.hasInstalls {
                if !page.uninstallHelp.isEmpty { HelpText(id: "versions-uninstall-help", text: page.uninstallHelp) }
                Button(texts.uninstallButton) { model.uninstall() }.disabled(!page.canUninstall)
                    .control("versions-uninstall", text: texts.uninstallButton, enabled: page.canUninstall, actions: ControlActions(click: { model.uninstall() }))
                switchBlock(page, texts)
            } else {
                installBlock(page, texts)
            }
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

    private func switchBlock(_ page: VersionsPageModel, _ texts: Texts) -> some View {
        VStack(alignment: .leading, spacing: 6) {
            Text(texts.switchField)
            HStack {
                ChoiceSelect(id: "versions-target", options: page.choices.map { ($0.version, $0.text) },
                             selected: page.target) { model.chooseTarget($0) }
                Button(texts.switchButton) { model.switchVersion() }.disabled(!page.canSwitch)
                    .control("versions-switch", text: texts.switchButton, enabled: page.canSwitch, actions: ControlActions(click: { model.switchVersion() }))
            }
            if !page.feedStatus.isEmpty {
                HelpText(id: "versions-feed-status", text: page.feedStatus, color: page.isFeedError ? .red : .secondary)
            }
            if !page.switchHelp.isEmpty { HelpText(id: "versions-switch-help", text: page.switchHelp) }
            if page.showStillUpdating { HelpText(id: "versions-still-updating", text: texts.switchStillUpdating, color: .orange) }
        }
    }

    private func installBlock(_ page: VersionsPageModel, _ texts: Texts) -> some View {
        VStack(alignment: .leading, spacing: 6) {
            Text(texts.installField)
            HStack {
                ChoiceSelect(id: "versions-install-method",
                             options: page.installOptions.map { (wireName($0.method.rawValue), $0.text) },
                             selected: page.installMethod.map { wireName($0.rawValue) }) { value in
                    if let method = InstallMethod.allCases.first(where: { wireName($0.rawValue) == value }) {
                        model.chooseInstallMethod(method)
                    }
                }
                Button(texts.installButton) { model.installAgent() }.disabled(!page.canInstall)
                    .control("versions-install", text: texts.installButton, enabled: page.canInstall, actions: ControlActions(click: { model.installAgent() }))
            }
            if !page.installHelp.isEmpty { HelpText(id: "versions-install-help", text: page.installHelp) }
        }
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
