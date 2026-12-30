import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The Add machine window (`add-machine`; U4, U5): the steps across the top (Server, Host key, Access, Check, Install),
/// the step's content, a call's busy line or its error, and Back / the step's action / Cancel (Close once it is set up)
/// at the bottom. Inside the Add subscription window (an embedded model) it has no header and no window of its own:
/// that window's header names the steps and its controls are that window's.
struct AddMachineView: View {
    static let size = NSSize(width: 680, height: 600)

    var instance = "add-machine"
    @Bindable var model: AddMachineModel
    let password: PasswordHolder

    var body: some View {
        if model.isEmbedded {
            steps
        } else {
            steps.controlWindow("add-machine", instance: instance)
        }
    }

    private var steps: some View {
        VStack(spacing: 0) {
            if model.showsStepHeader {
                StepHeader(model: model).padding(16)
                Divider()
            }
            ScrollView {
                VStack(alignment: .leading, spacing: 10) {
                    content
                    status
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(16)
            }
            Divider()
            AddMachineButtons(model: model).padding(12)
        }
        .frame(minWidth: Self.size.width, minHeight: model.isEmbedded ? 0 : Self.size.height)
    }

    @ViewBuilder private var content: some View {
        switch model.step {
        case .server: ServerStep(model: model, password: password)
        case .hostKey: HostKeyStep(model: model)
        case .access: AccessStep(model: model)
        case .check: CheckStep(model: model)
        case .install: InstallStep(model: model)
        }
        if model.step != .server { passwordState }
    }

    /// The password box lives on in the window's holder after the Server step: the engine still reports whether it is
    /// empty (the probe clears it), as the other clients' hidden box does. Never its text.
    private var passwordState: some View {
        Color.clear.frame(width: 0, height: 0)
            .control("add-machine-password", state: ["type": .string("PasswordBox"), "isEmpty": .bool(password.isEmpty)])
    }

    /// A call on its way, or the step's problem with its raw detail under it.
    @ViewBuilder private var status: some View {
        if model.isBusy {
            HStack(spacing: 6) {
                ProgressView().controlSize(.small)
                Text(model.busyText).foregroundStyle(.secondary)
            }
            .control("add-machine-busy", text: model.busyText)
        }
        if let error = model.error {
            VStack(alignment: .leading, spacing: 2) {
                Text(error).foregroundStyle(.red).fixedSize(horizontal: false, vertical: true)
                if model.hasErrorDetail {
                    Text(model.errorDetail).font(.system(.caption, design: .monospaced)).foregroundStyle(.secondary)
                        .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                }
            }
            .control("add-machine-error", text: error, texts: [error, model.errorDetail])
        }
    }
}

/// The steps' header: a number and a name each, the current one strong, the done ones checked.
private struct StepHeader: View {
    let model: AddMachineModel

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
                // The specs read model.IsCurrent and model.IsDone (docs/testing/harness/remote.md).
                .control("add-machine-step:\(item.step.wireName)", text: item.name,
                         state: ["isCurrent": .bool(item.isCurrent), "isDone": .bool(item.isDone)],
                         model: ["Step": .string(item.step.wireName), "Name": .string(item.name),
                                 "IsCurrent": .bool(item.isCurrent), "IsDone": .bool(item.isDone)])
            }
            Spacer(minLength: 0)
        }
        .control("add-machine-steps", texts: model.steps.flatMap(\.shownTexts))
    }
}

/// Back, the step's action and Cancel; on Install Cancel (the run), Retry after a failure and Close.
private struct AddMachineButtons: View {
    let model: AddMachineModel

    var body: some View {
        let texts = model.texts
        HStack {
            if model.step != .install && (model.step != .server || model.isEmbedded) {
                Button(texts.back) { model.goBack() }.disabled(!model.canGoBack)
                    .control("add-machine-back", text: texts.back, enabled: model.canGoBack,
                             actions: ControlActions(click: { model.goBack() }))
            }
            Spacer()
            // The step's action, or Retry, rightmost (the macOS order of a dialog's buttons).
            closeButton
            if model.step == .install { runButtons }
            action
            if model.canContinue {
                primary("add-machine-continue", texts.next, enabled: true) { model.goOn() }
            }
        }
    }

    @ViewBuilder private var action: some View {
        let texts = model.texts
        switch model.step {
        case .server:
            primary("add-machine-next", texts.next, enabled: !model.isBusy, asyncAction { await model.next() })
        case .hostKey:
            primary("add-machine-trust", model.trustText, enabled: !model.isBusy, asyncAction { await model.trust() })
        case .access:
            primary("add-machine-check", texts.checkServer, enabled: model.canCheck, asyncAction { await model.check() })
        case .check:
            primary("add-machine-setup", model.setUpText, enabled: model.canSetUp, asyncAction { await model.setUp() })
        case .install:
            EmptyView()
        }
    }

    @ViewBuilder private var runButtons: some View {
        let texts = model.texts
        if model.run.isRunning {
            let cancel = asyncAction { await model.cancelRun() }
            Button(model.run.isCancelling ? texts.cancelling : texts.cancel, action: cancel)
                .disabled(!model.run.canCancel)
                .control("add-machine-cancel-run", text: texts.cancel, enabled: model.run.canCancel,
                         actions: ControlActions(click: cancel))
        }
        if model.canRetry {
            let retry = asyncAction { await model.retry() }
            Button(texts.retry, action: retry).buttonStyle(.borderedProminent)
                .control("add-machine-retry", text: texts.retry, actions: ControlActions(click: retry))
        }
    }

    /// Cancel before the run, Close once it ended (not while it runs: the run's own Cancel is there).
    @ViewBuilder private var closeButton: some View {
        if !model.run.isRunning {
            Button(model.closeText) { model.close() }
                .keyboardShortcut(.cancelAction)
                .control("add-machine-close", text: model.closeText, actions: ControlActions(click: { model.close() }))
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
