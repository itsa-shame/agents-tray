import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The Add subscription window (`add-subscription`; docs/remote-agents/ui.md, U22): the path's steps across the top, the
/// step's page (the machine, the agent's install, the subscription), its busy line or error, and Back / Cancel / the
/// step's action at the bottom. A new server's steps are Add machine's own view, embedded, under this header.
struct AddSubscriptionView: View {
    /// Add machine's size: a new server's steps run in this window.
    static let size = AddMachineView.size

    let instance: String
    @Bindable var model: AddSubscriptionModel
    let password: PasswordHolder

    var body: some View {
        VStack(spacing: 0) {
            WizardHeader(model: model).padding(16)
            Divider()
            if model.isServerSteps, let server = model.server {
                AddMachineView(instance: instance, model: server, password: password)
            } else {
                ScrollView {
                    VStack(alignment: .leading, spacing: 10) {
                        page
                        WizardStatus(model: model)
                    }
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .padding(16)
                }
                Divider()
                WizardButtons(model: model).padding(12)
            }
        }
        .frame(minWidth: Self.size.width, minHeight: Self.size.height)
        .controlWindow("add-subscription", instance: instance)
    }

    @ViewBuilder private var page: some View {
        if model.isMachineStep { MachinePage(model: model) }
        if model.isAgentStep { InstallPage(model: model) }
        if model.isSubscriptionStep { SubscriptionPage(model: model) }
    }
}

/// The path's steps: a number and a name each, the current one strong, the done ones checked.
private struct WizardHeader: View {
    let model: AddSubscriptionModel

    var body: some View {
        HStack(spacing: 14) {
            ForEach(model.steps) { item in
                HStack(spacing: 5) {
                    ZStack {
                        Circle().fill(item.isCurrent ? Color.accentColor : Color.secondary.opacity(0.2))
                            .frame(width: 20, height: 20)
                        if item.isDone {
                            Image(systemName: "checkmark").font(.system(size: 9, weight: .bold))
                        } else {
                            Text(item.number).font(.system(size: 11, weight: .semibold))
                                .foregroundStyle(item.isCurrent ? Color.white : Color.secondary)
                        }
                    }
                    Text(item.name).fontWeight(item.isCurrent ? .semibold : .regular)
                        .foregroundStyle(item.isCurrent || item.isDone ? .primary : .secondary)
                        .lineLimit(1)
                }
                // The specs read model.IsCurrent and model.IsDone (docs/testing/harness/ui-ids.md).
                .control(item.controlId, text: item.name,
                         state: ["isCurrent": .bool(item.isCurrent), "isDone": .bool(item.isDone)],
                         model: ["Step": .string(item.step.rawValue), "Name": .string(item.name),
                                 "IsCurrent": .bool(item.isCurrent), "IsDone": .bool(item.isDone)])
            }
            Spacer(minLength: 0)
        }
        .control("add-subscription-steps", texts: model.steps.flatMap(\.shownTexts))
    }
}

/// A wait or a call on its way, or the step's problem with its raw detail under it.
private struct WizardStatus: View {
    let model: AddSubscriptionModel

    var body: some View {
        if model.isBusy {
            HStack(spacing: 6) {
                ProgressView().controlSize(.small)
                Text(model.busyText).foregroundStyle(.secondary)
            }
            .control("add-subscription-busy", text: model.busyText)
        }
        if let error = model.error {
            VStack(alignment: .leading, spacing: 2) {
                Text(error).foregroundStyle(.red).fixedSize(horizontal: false, vertical: true)
                if !model.errorDetail.isEmpty {
                    Text(model.errorDetail).font(.system(.caption, design: .monospaced)).foregroundStyle(.secondary)
                        .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                }
            }
            .control("add-subscription-error", text: error, texts: [error, model.errorDetail])
        }
    }
}

/// Back on the leading edge; Cancel / Close, then the step's action at the trailing edge as the default button.
private struct WizardButtons: View {
    let model: AddSubscriptionModel

    var body: some View {
        let texts = model.texts
        HStack {
            Button(texts.back) { model.goBack() }.disabled(!model.canGoBack)
                .control("add-subscription-back", text: texts.back, enabled: model.canGoBack,
                         actions: ControlActions(click: { model.goBack() }))
            Spacer()
            Button(model.closeText) { model.close() }
                .keyboardShortcut(.cancelAction)
                .control("add-subscription-close", text: model.closeText, actions: ControlActions(click: { model.close() }))
            action
        }
    }

    @ViewBuilder private var action: some View {
        let texts = model.texts
        if model.isMachineStep {
            primary("add-subscription-next", texts.next, enabled: model.canNext) { model.next() }
        } else if model.isAgentStep {
            primary("add-subscription-install", texts.installButton, enabled: model.canInstall) { model.install() }
        } else if model.showAddButton {
            primary("add-subscription-add", model.addText, enabled: model.canAdd) { model.add() }
        } else if model.showSignIn {
            primary("add-subscription-sign-in", texts.signIn, enabled: model.canSignIn) { model.signIn() }
        }
    }

    private func primary(_ id: String, _ text: String, enabled: Bool, _ action: @escaping @MainActor () -> Void)
        -> some View
    {
        Button(text, action: action).buttonStyle(.borderedProminent).keyboardShortcut(.defaultAction)
            .disabled(!enabled)
            .control(id, text: text, enabled: enabled, actions: ControlActions(click: action))
    }
}
