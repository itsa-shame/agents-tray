import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The selected server's details: its connection with the problem and when it is tried again, address, key, server
/// part; Update (U11: inline, its steps under it; the prominent button while the part needs it) and Clean…; the links
/// to its subscriptions, agents' CLIs and folders on their pages.
struct MachineDetailsView: View {
    private static let labelWidth: CGFloat = 130

    let model: MachinesPageModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 6) {
            fact(texts.machineConnectionField, model.connectionText, id: "machine-connection",
                 color: stateColor(MachineStates.level(model.selected)))
            if let problem = model.problemText {
                HelpText(id: "machine-problem", text: problem, color: .orange).padding(.leading, Self.labelWidth + 8)
            }
            fact(texts.machineAddressField, model.addressText, id: "machine-address")
            fact(texts.machineKeyField, model.keyText, id: "machine-key")
            fact(texts.machineBuildField, model.buildText, id: "machine-build")
            fact(texts.machineMemoryField, model.memoryText, id: "machine-memory")
            if !model.updateHelp.isEmpty { HelpText(id: "machine-update-help", text: model.updateHelp, color: .orange) }
            buttons
            HelpText(id: "machine-clean-help", text: texts.cleanHelp)
            if model.hasUpdateDone {
                Text(model.updateDoneText).fontWeight(.semibold).control("machine-update-done", text: model.updateDoneText)
            }
            if model.showsUpdate { RunStepsView(run: model.updateRun, texts: texts) }
            links
        }
        .control("machine-details")
    }

    private func fact(_ label: String, _ value: String, id: String, color: Color = .primary) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 8) {
            Text(label).foregroundStyle(.secondary).frame(width: Self.labelWidth, alignment: .leading)
            Text(value).foregroundStyle(color).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                .control(id, text: value)
        }
    }

    @ViewBuilder private var buttons: some View {
        let texts = model.texts
        let update = asyncAction { await model.update() }
        HStack {
            if model.updateNeeded {
                Button(texts.updateMachine, action: update).buttonStyle(.borderedProminent).disabled(!model.canUpdate)
                    .control("machine-update", text: texts.updateMachine, enabled: model.canUpdate,
                             state: ["kind": .string("Accent")], actions: ControlActions(click: update))
            } else {
                Button(texts.updateMachine, action: update).disabled(!model.canUpdate)
                    .control("machine-update", text: texts.updateMachine, enabled: model.canUpdate,
                             state: ["kind": .string("Standard")], actions: ControlActions(click: update))
            }
            Button(texts.cleanMachine) { model.clean() }.disabled(!model.canClean)
                .control("machine-clean", text: texts.cleanMachine, enabled: model.canClean,
                         actions: ControlActions(click: { model.clean() }))
        }
    }

    private var links: some View {
        HStack(spacing: 16) {
            Button(model.subscriptionsLink) { model.openSubscriptions() }.buttonStyle(.link)
                .control("machine-subscriptions", text: model.subscriptionsLink,
                         actions: ControlActions(click: { model.openSubscriptions() }))
            Button(model.installsLink) { model.openInstalls() }.buttonStyle(.link)
                .control("machine-installs", text: model.installsLink,
                         actions: ControlActions(click: { model.openInstalls() }))
            Button(model.foldersLink) { model.openFolders() }.buttonStyle(.link)
                .control("machine-folders", text: model.foldersLink,
                         actions: ControlActions(click: { model.openFolders() }))
        }
    }
}
