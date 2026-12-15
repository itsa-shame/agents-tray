import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// Machine: the help, then this computer, the stored servers and "A new server…", each with what it has of the agent.
struct MachinePage: View {
    let model: AddSubscriptionModel

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Text(model.machineStepHelp).fixedSize(horizontal: false, vertical: true)
            ForEach(model.machineOptions) { option in
                WizardRadio(id: option.controlId, text: option.text, detail: option.detail, isChecked: option.isChecked,
                            isEnabled: option.isEnabled,
                            model: ["Value": .string(option.value), "Text": .string(option.text),
                                    "Detail": .string(option.detail), "IsChecked": .bool(option.isChecked),
                                    "IsEnabled": .bool(option.isEnabled)]) {
                    model.chooseMachine(option.value)
                }
            }
        }
    }
}

/// A radio row with its detail under it, reporting its model to the engine (the specs read `model.IsChecked`).
private struct WizardRadio: View {
    let id: String
    let text: String
    var detail = ""
    let isChecked: Bool
    var isEnabled = true
    let model: [String: ControlValue]
    let choose: @MainActor () -> Void

    var body: some View {
        Button(action: choose) {
            HStack(alignment: .firstTextBaseline, spacing: 6) {
                Image(systemName: isChecked ? "largecircle.fill.circle" : "circle")
                    .foregroundStyle(isChecked ? Color.accentColor : .secondary)
                VStack(alignment: .leading, spacing: 1) {
                    Text(text)
                    if !detail.isEmpty {
                        Text(detail).font(.caption).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
                    }
                }
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .disabled(!isEnabled)
        .control(id, text: text, texts: [text, detail], enabled: isEnabled,
                 state: ["isChecked": .bool(isChecked), "detail": .string(detail)], model: model,
                 actions: ControlActions(click: choose))
    }
}

/// The agent's install: what is missing where, the methods, the command the picked one runs.
struct InstallPage: View {
    let model: AddSubscriptionModel

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HelpText(id: "add-subscription-install-intro", text: model.installIntro, color: .primary)
            Text(model.texts.installField)
            ForEach(model.methodOptions) { option in
                WizardRadio(id: option.controlId, text: option.text, isChecked: option.isChecked,
                            model: ["Text": .string(option.text), "IsChecked": .bool(option.isChecked)]) {
                    model.chooseMethod(option.method)
                }
            }
            if !model.installHelp.isEmpty {
                Text(model.installHelp).font(.system(.callout, design: .monospaced)).foregroundStyle(.secondary)
                    .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                    .control("add-subscription-install-help", text: model.installHelp)
            }
        }
    }
}

/// The subscription: another folder (Claude's also as a setup token), or the main subscription's sign-in.
struct SubscriptionPage: View {
    @Bindable var model: AddSubscriptionModel

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            if model.showTokenForm { tokenForm }
            if model.showFolderForm { folderForm }
            if model.showSignIn { signIn }
        }
    }

    private var tokenForm: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 8) {
            Text(texts.addHelp).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
            if model.canUseFolder {
                Button(texts.useOwnFolder) { model.useFolder() }.buttonStyle(.link)
                    .control("add-subscription-use-folder", text: texts.useOwnFolder,
                             actions: ControlActions(click: { model.useFolder() }))
            }
            if !model.tokenNote.isEmpty { HelpText(id: "add-subscription-token-note", text: model.tokenNote) }
            FillField(id: "add-subscription-name", placeholder: texts.addName, text: $model.tokenName)
            FillField(id: "add-subscription-token", placeholder: texts.addToken, text: $model.token, secure: true) {
                model.add()
            }
            Button(texts.addGetToken) { model.getToken() }.buttonStyle(.link)
                .control("add-subscription-get-token", text: texts.addGetToken,
                         actions: ControlActions(click: { model.getToken() }))
            if let error = model.tokenError { HelpText(id: "add-subscription-token-error", text: error, color: .red) }
        }
    }

    private var folderForm: some View {
        let texts = model.texts
        let isAgy = model.agent == .antigravity
        let help = switch model.agent {
        case .claude: texts.claudeAddHelp
        case .antigravity: texts.agyAddHelp
        default: texts.codexAddHelp
        }
        let nothing = switch model.agent {
        case .claude: texts.claudeSeedNothing
        case .antigravity: texts.agySeedNothing
        default: texts.codexSeedNothing
        }
        return VStack(alignment: .leading, spacing: 8) {
            Text(help).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
            if model.canUseToken {
                Button(texts.useSetupToken) { model.useToken() }.buttonStyle(.link)
                    .control("add-subscription-use-token", text: texts.useSetupToken,
                             actions: ControlActions(click: { model.useToken() }))
            }
            if isAgy { HelpText(id: "add-subscription-folder-warning", text: texts.agyAddWarning, color: .orange) }
            FillField(id: "add-subscription-folder-name", placeholder: texts.addName, text: $model.folderName) {
                model.add()
            }
            Text(model.copyField)
            if model.seeds.isEmpty { Text(nothing).foregroundStyle(.secondary) }
            ForEach(model.seeds, id: \.item.key) { seed in
                CheckChoice(id: "seed:\(seed.item.key)", text: seed.text, isChecked: seed.chosen) {
                    model.toggleSeed(seed.item.key)
                }
            }
            if let error = model.folderError { HelpText(id: "add-subscription-folder-error", text: error, color: .red) }
        }
    }

    private var signIn: some View {
        VStack(alignment: .leading, spacing: 8) {
            HelpText(id: "add-subscription-sign-in-intro", text: model.signInIntro, color: .primary)
            if model.canSignIn {
                // The name the main subscription gets in the tray; empty keeps the one it has.
                TextField(model.signInNameHint, text: $model.signInName)
                    .textFieldStyle(.roundedBorder).frame(maxWidth: 320)
                    .onSubmit { model.signIn() }
                    .control("add-subscription-sign-in-name", text: model.signInName,
                             actions: ControlActions(fill: { model.signInName = $0 }, submit: { model.signIn() }))
                HelpText(id: "add-subscription-sign-in-name-help", text: model.texts.signInNameHelp)
                if let error = model.signInError {
                    HelpText(id: "add-subscription-sign-in-name-error", text: error, color: .red)
                }
            }
            if model.signedIn {
                Text(model.doneText).fontWeight(.semibold).foregroundStyle(.green)
                    .control("add-subscription-signed-in", text: model.doneText)
            }
        }
    }
}
