import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The card under the menu-bar icon. It opens downward from the menu bar, so it is mirrored: the footer with the gear
/// next to the menu bar, then Recent, the running sessions, the subscriptions, the launch line, and the title strip at
/// the bottom; each section keeps its own order inside. Adding a subscription opens its own window.
struct CardView: View {
    let model: CardModel

    var body: some View {
        VStack(spacing: 0) {
            CardFooter(model: model)
            Divider()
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
                        .help(model.launchNote)
                        .control("card-launch-note", text: model.launchNote)
                }
                if model.isLaunchCopying {
                    Group {
                        if let fraction = model.launchCopyFraction {
                            ProgressView(value: fraction)
                        } else {
                            ProgressView().progressViewStyle(.linear)
                        }
                    }
                    .controlSize(.small)
                    .control("card-launch-progress", state: ["value": .number((model.launchCopyFraction ?? 0) * 100)])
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
            FolderMenuButton(model: model)
                .disabled(model.selectedTile == nil)
            // While an agent is on its way: gives its launch up.
            if model.isLaunching {
                Button {
                    model.cancelLaunches()
                } label: {
                    Image(systemName: "xmark")
                }
                .buttonStyle(.borderless)
                .help(model.texts.cancelLaunch)
                .control("card-cancel-launch", state: ["tooltip": .string(model.texts.cancelLaunch)],
                         actions: ControlActions(click: { model.cancelLaunches() }))
            }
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
