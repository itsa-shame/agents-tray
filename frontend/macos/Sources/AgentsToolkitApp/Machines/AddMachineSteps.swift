import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A form row: the label on the left, the control and its help on the right.
private struct FormRow<Content: View>: View {
    static var labelWidth: CGFloat { 180 }

    let label: String
    /// The label's own id, where a spec reads it (`add-machine-password-label`).
    var labelId: String?
    @ViewBuilder var content: Content

    var body: some View {
        HStack(alignment: .firstTextBaseline, spacing: 10) {
            if let labelId {
                labelText.control(labelId, text: label)
            } else {
                labelText
            }
            VStack(alignment: .leading, spacing: 3) { content }.frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    private var labelText: some View {
        Text(label).frame(width: Self.labelWidth, alignment: .leading)
    }
}

/// Server: address, port, login, how it signs in (password, a key file, as in the SSH configuration), the password
/// (or a key login's sudo password) in a secure field only.
struct ServerStep: View {
    @Bindable var model: AddMachineModel
    let password: PasswordHolder

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            FormRow(label: texts.addressField) {
                FillField(id: "add-machine-address", placeholder: texts.addressHint, text: $model.address)
            }
            FormRow(label: texts.portField) {
                FillField(id: "add-machine-port", placeholder: "22", text: $model.portText).frame(width: 90)
            }
            FormRow(label: texts.loginField) {
                FillField(id: "add-machine-login", placeholder: "", text: $model.login)
                HelpText(id: "add-machine-login-help", text: texts.loginHelp)
            }
            FormRow(label: texts.authField) {
                auth(.password, texts.authPassword, "Password")
                auth(.keyFile, texts.authKeyFile, "KeyFile")
                if model.isKeyFileAuth { keyFile }
                auth(.sshConfig, texts.authSshConfig, "SshConfig")
            }
            FormRow(label: model.passwordLabel, labelId: "add-machine-password-label") {
                // The engine reads whether it is empty, never its text.
                PasswordBox(holder: password, placeholder: "")
                    .frame(height: 22)
                    // The type as the other clients report a password box; its text is never reported.
                    .control("add-machine-password",
                             state: ["type": .string("PasswordBox"), "isEmpty": .bool(password.isEmpty)],
                             actions: ControlActions(fill: { password.fill($0) }))
                if model.passwordAgain {
                    HelpText(id: "add-machine-password-again", text: texts.retryNeedsPassword, color: .orange)
                }
                HelpText(id: "add-machine-password-help", text: texts.passwordHelp)
            }
        }
    }

    private func auth(_ choice: SetupAuth, _ text: String, _ name: String) -> some View {
        RadioChoice(id: "add-machine-auth:\(name)", text: text, isChecked: model.auth == choice) {
            model.chooseAuth(choice)
        }
    }

    private var keyFile: some View {
        HStack {
            FillField(id: "add-machine-key-file", placeholder: model.texts.keyFileField, text: $model.keyFile)
            let browse = asyncAction { await model.browseKey() }
            Button(model.texts.browse, action: browse)
                .control("add-machine-browse", text: model.texts.browse, actions: ControlActions(click: browse))
        }
        .padding(.leading, 22)
    }
}

/// Host key: how to compare it, its type and fingerprint; a key trusted already says so, one that moved says to
/// compare again.
struct HostKeyStep: View {
    let model: AddMachineModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            HelpText(id: "add-machine-key-help", text: texts.hostKeyText, color: .primary)
            FormRow(label: texts.hostKeyTypeField) {
                Text(model.hostKeyType).control("add-machine-key-type", text: model.hostKeyType)
            }
            FormRow(label: texts.fingerprintField) {
                Text(model.fingerprint).font(.system(.body, design: .monospaced)).textSelection(.enabled)
                    .fixedSize(horizontal: false, vertical: true)
                    .control("add-machine-fingerprint", text: model.fingerprint)
            }
            if model.hostKeyTrusted { HelpText(id: "add-machine-key-trusted", text: texts.hostKeyTrusted, color: .green) }
            if model.hostKeyMoved { HelpText(id: "add-machine-key-moved", text: texts.hostKeyMoved, color: .orange) }
        }
    }
}

/// Access: the name in the tray, the public key the agents' account gets (or a new pair), the agents to install, and
/// decision 22's note.
struct AccessStep: View {
    @Bindable var model: AddMachineModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            FormRow(label: texts.machineNameField) {
                FillField(id: "add-machine-name", placeholder: "", text: $model.name)
            }
            FormRow(label: texts.publicKeyField) {
                HStack {
                    ChoiceSelect(id: "add-machine-key", options: model.keyOptions.map { ($0.path, $0.text) },
                                 selected: model.selectedKey, choose: { model.chooseKey($0) }, fitsOptions: false)
                    let create = asyncAction { await model.newKey() }
                    Button(texts.newKeyPair, action: create).disabled(model.isBusy)
                        .control("add-machine-new-key", text: texts.newKeyPair, enabled: !model.isBusy,
                                 actions: ControlActions(click: create))
                }
                if model.hasNoKeys { HelpText(id: "add-machine-no-keys", text: texts.noPublicKeys, color: .orange) }
                HelpText(id: "add-machine-key-field-help", text: texts.publicKeyHelp)
            }
            FormRow(label: texts.agentsToInstallField) {
                ForEach(model.agentChoices) { choice in
                    CheckChoice(id: choice.id, text: choice.agent.displayName, isChecked: choice.isChecked,
                                enabled: choice.isEnabled) {
                        model.toggleAgent(choice.agent)
                    }
                }
                if model.isEmbedded { HelpText(id: "add-machine-required-agent", text: model.requiredAgentNote) }
            }
            Text(texts.agentsNote).font(.callout).fixedSize(horizontal: false, vertical: true)
                .padding(10)
                .background(Color.accentColor.opacity(0.1), in: RoundedRectangle(cornerRadius: 6))
                .control("add-machine-note", text: texts.agentsNote)
            FormRow(label: texts.agentsRightsField) {
                CheckChoice(id: "add-machine-agents-sudo", text: texts.agentsSudo, isChecked: model.agentsSudo) {
                    model.toggleAgentsSudo()
                }
                HelpText(id: "add-machine-agents-sudo-help", text: texts.agentsSudoHelp)
            }
        }
    }
}

/// Check: "Checking the server…", then the findings; a refusal; decision 20's box with Clean first (the clean in
/// place).
struct CheckStep: View {
    let model: AddMachineModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            if !model.findings.isEmpty {
                VStack(alignment: .leading, spacing: 6) {
                    ForEach(model.findings, id: \.label) { finding in
                        FormRow(label: finding.label) {
                            Text(finding.value).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                        }
                    }
                }
                .control("add-machine-findings", texts: model.findings.flatMap { [$0.label, $0.value] })
            }
            if model.hasRefusal { refusal }
            if model.hasExisting { existing }
            if let clean = model.clean { CleanContentView(model: clean, inPlace: true) }
        }
    }

    private var refusal: some View {
        VStack(alignment: .leading, spacing: 3) {
            Text(model.texts.checkRefused).fontWeight(.semibold)
            Text(model.refusalText).foregroundStyle(.red).fixedSize(horizontal: false, vertical: true)
            if !model.refusalDetail.isEmpty {
                Text(model.refusalDetail).font(.system(.caption, design: .monospaced)).foregroundStyle(.secondary)
                    .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
            }
        }
        .control("add-machine-refusal", text: model.refusalText,
                 texts: [model.texts.checkRefused, model.refusalText, model.refusalDetail].filter { !$0.isEmpty })
    }

    private var existing: some View {
        VStack(alignment: .leading, spacing: 6) {
            Text(model.texts.existingTitle).fontWeight(.semibold)
            Text(model.existingText).fixedSize(horizontal: false, vertical: true)
            if model.canCleanFirst {
                Button(model.texts.cleanFirst) { model.startCleanFirst() }
                    .control("add-machine-clean-first", text: model.texts.cleanFirst,
                             actions: ControlActions(click: { model.startCleanFirst() }))
            }
        }
        .padding(10)
        .background(Color.orange.opacity(0.12), in: RoundedRectangle(cornerRadius: 6))
        .control("add-machine-existing", text: model.existingText,
                 texts: [model.texts.existingTitle, model.existingText])
    }
}

/// Install: "This takes a few minutes" while it runs, or the result above the steps (U21); the steps and their output.
struct InstallStep: View {
    let model: AddMachineModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            if model.run.isRunning {
                HelpText(id: "add-machine-takes-minutes", text: model.texts.runTakesMinutes)
            }
            if model.succeeded {
                Text(model.doneText).font(.headline).foregroundStyle(.green)
                    .control("add-machine-done", text: model.doneText)
            }
            RunStepsView(run: model.run, texts: model.texts, fillsHeight: true)
        }
    }
}
