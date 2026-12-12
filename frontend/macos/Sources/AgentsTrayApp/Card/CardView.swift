import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The card under the menu-bar icon. It opens downward from the menu bar, so it is mirrored: the footer with the gear
/// next to the menu bar, then Recent, the running sessions, the subscriptions, the launch line, and the title strip at
/// the bottom; each section keeps its own order inside. The Claude form ("+" → Claude) takes the content's place.
struct CardView: View {
    let model: CardModel

    var body: some View {
        VStack(spacing: 0) {
            CardFooter(model: model)
            Divider()
            if model.adding {
                AddClaudeForm(model: model)
                Divider()
            } else {
                if !model.recent.isEmpty {
                    RecentSection(model: model)
                    Divider()
                }
                SessionsSection(model: model)
                Divider()
                if model.hasAgents {
                    SubscriptionsSection(model: model)
                    Divider()
                    LaunchLine(model: model)
                } else {
                    NoAgentsSection(model: model)
                }
            }
            TitleStrip(model: model)
        }
        .frame(width: CardStyle.width)
        .fixedSize(horizontal: false, vertical: true)
        .controlWindow("card")
    }
}

/// The 32 pt strip at the card's bottom: the title on the left, the session summary and the mark at the right end.
struct TitleStrip: View {
    let model: CardModel

    var body: some View {
        HStack(spacing: CardStyle.small) {
            Text(model.texts.appTitle).font(CardStyle.caption)
            Spacer()
            Text(model.sessionSummary).font(CardStyle.caption).foregroundStyle(.secondary)
            RobotMarkView(size: 16)
        }
        .padding(.horizontal, CardStyle.edge)
        .frame(height: 32)
    }
}

/// What "New agent" starts and where, the button and the folder menu beside it.
struct LaunchLine: View {
    private static let iconSide: CGFloat = 12
    private static let spinnerScale: CGFloat = 0.7

    let model: CardModel

    /// Where the agent starts, that a launch is still opening, or why the selected server cannot be reached (U14).
    private var tooltip: String {
        if model.isLaunching { return model.texts.openingAgent }
        if let tile = model.selectedTile, !tile.isAvailable { return tile.unavailableText }
        return model.launchName.isEmpty ? model.defaultFolder : "\(model.launchName) · \(model.defaultFolder)"
    }

    /// New agent can start: a tile is selected and its machine can be reached.
    private var canStart: Bool { model.selectedTile != nil && model.canStartAgent }

    var body: some View {
        HStack(alignment: .center, spacing: CardStyle.gap) {
            VStack(alignment: .leading, spacing: 2) {
                Text(model.launchName).font(CardStyle.title).lineLimit(1)
                    .control("card-launch-name", text: model.launchName)
                HStack(spacing: CardStyle.tiny) {
                    if model.folderPinned { Image(systemName: "pin.fill").font(.system(size: 9)) }
                    Text(model.defaultFolder).lineLimit(1).truncationMode(.middle)
                }
                .font(CardStyle.caption).foregroundStyle(.secondary)
                if !model.launchNote.isEmpty {
                    Text(model.launchNote).font(CardStyle.caption).foregroundStyle(.orange).lineLimit(2)
                        .control("card-launch-note", text: model.launchNote)
                }
            }
            Spacer(minLength: 0)
            Button {
                model.newAgent()
            } label: {
                Label {
                    Text(model.texts.newAgent)
                } icon: {
                    // A launch waits for its agent to open: a spinner where the plus is; the button stays clickable.
                    if model.isLaunching {
                        ProgressView().controlSize(.small).scaleEffect(Self.spinnerScale)
                            .frame(width: Self.iconSide, height: Self.iconSide)
                    } else {
                        Image(systemName: "plus")
                    }
                }
            }
            .buttonStyle(.borderedProminent)
            .disabled(!canStart)
            .help(tooltip)
            .control("card-new-agent", text: model.texts.newAgent, enabled: canStart,
                     state: ["isBusy": .bool(model.isLaunching), "tooltip": .string(tooltip)],
                     actions: ControlActions(click: { model.newAgent() }))
            DataMenuButton(id: "card-new-agent-folders", menu: model.foldersMenu, present: model.present,
                           help: model.texts.newAgentIn) {
                Image(systemName: "chevron.down")
            }
            .menuStyle(.borderedButton)
            .disabled(model.selectedTile == nil)
        }
        .padding(.horizontal, CardStyle.edge)
        .padding(.vertical, CardStyle.gap)
    }
}

/// The footer next to the menu bar: the gear.
struct CardFooter: View {
    let model: CardModel

    var body: some View {
        HStack {
            Spacer()
            Button {
                model.openSettings()
            } label: {
                Image(systemName: "gearshape")
            }
            .buttonStyle(.borderless)
            .help(model.texts.settings)
            .control("card-settings", state: ["tooltip": .string(model.texts.settings)], actions: ControlActions(click: { model.openSettings() }))
        }
        .padding(.horizontal, CardStyle.edge)
        .padding(.vertical, CardStyle.small)
    }
}

/// A card without agents: where they get installed.
struct NoAgentsSection: View {
    let model: CardModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.small) {
            Text(model.texts.noAgentsTitle).font(CardStyle.title)
            Text(model.texts.noAgentsText).font(CardStyle.caption).foregroundStyle(.secondary)
                .fixedSize(horizontal: false, vertical: true)
            Button(model.texts.openInstallations) { model.openSettings(.versions) }
                .control("card-open-installations", text: model.texts.openInstallations, actions: ControlActions(click: { model.openSettings(.versions) }))
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(CardStyle.edge)
    }
}

/// Claude's form in the card: name, setup token, Get a token…, the error, Add and Cancel.
struct AddClaudeForm: View {
    @Bindable var model: CardModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.gap) {
            Text(model.texts.addTitle).font(CardStyle.title)
            Text(model.texts.addHelp).font(CardStyle.caption).foregroundStyle(.secondary)
                .fixedSize(horizontal: false, vertical: true)
            TextField(model.texts.addName, text: $model.addName).textFieldStyle(.roundedBorder)
                .control("card-add-name", text: model.addName,
                         actions: ControlActions(fill: { model.addName = $0 }))
            SecureField(model.texts.addToken, text: $model.addToken).textFieldStyle(.roundedBorder)
                .control("card-add-token", actions: ControlActions(fill: { model.addToken = $0 }))
            Button(model.texts.addGetToken) { model.getToken() }
                .buttonStyle(.link)
                .control("card-add-get-token", text: model.texts.addGetToken, actions: ControlActions(click: { model.getToken() }))
            if let error = model.addError {
                Text(error).font(CardStyle.caption).foregroundStyle(.red)
                    .control("card-add-error", text: error)
            }
            HStack {
                Spacer()
                Button(model.texts.cancel) { model.cancelAdd() }
                    .keyboardShortcut(.cancelAction)
                    .control("card-add-cancel", text: model.texts.cancel, actions: ControlActions(click: { model.cancelAdd() }))
                Button(model.texts.addButton) { model.confirmAdd() }
                    .keyboardShortcut(.defaultAction)
                    .disabled(model.addBusy)
                    .control("card-add-confirm", text: model.texts.addButton, enabled: !model.addBusy,
                             actions: ControlActions(click: { model.confirmAdd() }))
            }
        }
        .padding(CardStyle.edge)
    }
}

/// A section's header: its title and, on the right, its actions.
struct SectionHeader<Actions: View>: View {
    let title: String
    @ViewBuilder var actions: Actions

    var body: some View {
        HStack {
            Text(title).font(CardStyle.title)
            Spacer()
            actions
        }
    }
}
