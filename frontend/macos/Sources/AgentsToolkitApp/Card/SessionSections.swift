import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The running sessions: a line each with its state, details and context fill; a click brings its terminal forward,
/// the hovered line shows its buttons (go to window, open folder, stop).
struct SessionsSection: View {
    let model: CardModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.small) {
            SectionHeader(title: model.texts.activeSessions) {
                let count = model.sessions.isEmpty ? "" : String(model.sessions.count)
                Text(count).font(CardStyle.caption).foregroundStyle(.secondary)
                    .control("card-session-count", text: count)
            }
            .padding(.horizontal, CardStyle.gap)
            if let error = model.error {
                Label(error, systemImage: "exclamationmark.triangle").font(CardStyle.caption).foregroundStyle(.orange)
                    .padding(.horizontal, CardStyle.gap)
            }
            if model.sessions.isEmpty {
                Text(model.texts.noSessions).font(CardStyle.caption).foregroundStyle(.secondary)
                    .padding(.horizontal, CardStyle.gap)
                    .control("card-no-sessions", text: model.texts.noSessions)
            }
            ForEach(model.sessions) { row in
                SessionLine(row: row, model: model)
            }
        }
        .padding(.horizontal, CardStyle.small)
        .padding(.vertical, CardStyle.gap)
    }
}

struct SessionLine: View {
    let row: SessionRow
    let model: CardModel
    @State var hovered = false

    var body: some View {
        HStack(alignment: .top, spacing: CardStyle.small) {
            Circle().fill(CardStyle.status(row)).frame(width: 6, height: 6).padding(.top, 6)
            VStack(alignment: .leading, spacing: 1) {
                HStack(spacing: CardStyle.tiny) {
                    if row.isServer {
                        ServerMark(size: 10, help: row.machineName)
                            .control("session-machine", text: row.machineName)
                    }
                    Text(row.title).font(CardStyle.body).lineLimit(1)
                    if row.detached && !row.attaching {
                        Image(systemName: "powerplug").font(.system(size: 9)).foregroundStyle(.orange)
                            .help(model.texts.detached)
                            .control("session-detached", text: model.texts.detached)
                    }
                    if row.attaching {
                        ProgressView().controlSize(.mini).help(model.texts.attaching)
                            .control("session-attaching", text: model.texts.attaching)
                    }
                }
                Text(row.details).font(CardStyle.caption).foregroundStyle(.secondary).lineLimit(1)
            }
            Spacer(minLength: CardStyle.gap)
            if hovered { buttons }
            VStack(alignment: .trailing, spacing: 3) {
                Text(row.percentText).font(CardStyle.body).foregroundStyle(row.warn ? Color.red : Color.primary)
                if row.hasPercent {
                    Meter(fraction: row.percent / 100, color: row.warn ? .red : .accentColor).frame(width: 56)
                }
            }
        }
        .padding(.horizontal, CardStyle.tiny)
        .padding(.vertical, 3)
        .background(RoundedRectangle(cornerRadius: 5).fill(hovered ? Color.primary.opacity(0.08) : .clear))
        .contentShape(Rectangle())
        .onTapGesture { model.focus(row) }
        .onHover { hovered = $0 }
        .help(row.tip)
        .contextMenu {
            if row.showAttach { Button(model.texts.attachSession) { model.focus(row) } }
            if row.showFocus { Button(model.texts.goToWindow) { model.focus(row) } }
            if row.canOpenFolder { Button(model.texts.openFolder) { model.openFolder(of: row) } }
            if row.hasConflicts { Button(model.texts.conflictsTip) { model.resolve(row) } }
            Divider()
            Button(model.texts.stopSession) { model.stop(row) }
        }
        // `session:<session id>` on every machine, as the other clients name it (docs/testing/harness/ui-ids.md).
        .control("session:\(row.sessionId.isEmpty ? "codex-\(row.pid)" : row.sessionId)",
                 text: row.title,
                 model: [
                     "Row.Title": .string(row.title), "Row.Working": .bool(row.working),
                     "Row.PercentText": .string(row.percentText), "Row.Details": .string(row.details),
                     "Row.Waiting": .bool(row.waiting), "Row.Detached": .bool(row.detached),
                     "Row.Pid": .of(row.pid), "Row.Cwd": .string(row.cwd),
                     "Row.SessionId": .string(row.sessionId), "Row.HasPercent": .bool(row.hasPercent),
                     "Row.Percent": .of(row.percent), "Row.Warn": .bool(row.warn), "Row.Agent": .string(wireName(row.agent.rawValue)),
                     "Row.MachineId": .of(row.machineId), "Row.MachineName": .string(row.machineName),
                     "Row.Attaching": .bool(row.attaching), "Row.HasConflicts": .bool(row.hasConflicts),
                     "Row.LocalFolder": .of(row.localFolder), "Row.CanOpenFolder": .bool(row.canOpenFolder),
                     "Row.FolderToOpen": .of(row.folderToOpen)
                 ],
                 actions: ControlActions(click: { model.focus(row) }, hover: { hovered = $0 }))
    }
}

extension SessionLine {
    /// The hovered row's buttons (U15): Attach a terminal (a detached server's session), Go to window, Open folder (a
    /// server's: the local folder its copy is of), Resolve… (conflicts or a diverged branch), Stop.
    @ViewBuilder var buttons: some View {
        let texts = model.texts
        if row.showAttach {
            RowButton(id: "attach", symbol: "apple.terminal", help: texts.attachSession) { model.focus(row) }
        }
        if row.showFocus {
            RowButton(id: "focus", symbol: "macwindow", help: texts.goToWindow) { model.focus(row) }
        }
        if row.canOpenFolder {
            RowButton(id: "open-folder", symbol: "folder", help: texts.openFolder) { model.openFolder(of: row) }
        }
        if row.hasConflicts {
            RowButton(id: "resolve", symbol: "exclamationmark.triangle", help: texts.conflictsTip) { model.resolve(row) }
                .foregroundStyle(.orange)
        }
        RowButton(id: "stop", symbol: "stop.circle", help: texts.stopSession) { model.stop(row) }
    }
}

/// A small icon button of a row (its id plain, reached through the row: `["session:…", "stop"]`).
struct RowButton: View {
    let id: String
    let symbol: String
    let help: String
    let action: @MainActor () -> Void

    var body: some View {
        Button(action: action) { Image(systemName: symbol) }
            .buttonStyle(.borderless)
            .help(help)
            .control(id, actions: ControlActions(click: action))
    }
}

/// The recent finished sessions (pins first) and the way to the history.
struct RecentSection: View {
    let model: CardModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.small) {
            SectionHeader(title: model.texts.recentSessions) {
                Button {
                    model.openHistory()
                } label: {
                    Label(model.texts.historyButton, systemImage: "clock")
                }
                .buttonStyle(.borderless)
                .font(CardStyle.caption)
                .control("card-history", text: model.texts.historyButton, actions: ControlActions(click: { model.openHistory() }))
            }
            .padding(.horizontal, CardStyle.gap)
            ForEach(model.recent) { row in
                RecentLine(row: row, texts: model.texts, inHistory: false,
                           resume: { model.resume(row) }, togglePin: { model.togglePinned(row) })
            }
        }
        .padding(.horizontal, CardStyle.small)
        .padding(.vertical, CardStyle.gap)
    }
}

/// A finished session's line: in the card with Resume, in the history the line itself resumes (`open`); the pin
/// shows while it is hovered or pinned.
struct RecentLine: View {
    let row: RecentRow
    let texts: Texts
    let inHistory: Bool
    let resume: @MainActor () -> Void
    let togglePin: @MainActor () -> Void
    @State var hovered = false

    var body: some View {
        HStack(alignment: .top, spacing: CardStyle.small) {
            Image(systemName: row.isPinned ? "pin.fill" : "clock").font(.system(size: 10)).foregroundStyle(.secondary)
                .frame(width: 12).padding(.top, 3)
            VStack(alignment: .leading, spacing: 1) {
                Text(row.title).font(CardStyle.body).lineLimit(1)
                Text(row.details).font(CardStyle.caption).foregroundStyle(.secondary).lineLimit(1)
            }
            .contentShape(Rectangle())
            .onTapGesture { if inHistory { resume() } }
            .control("open", text: row.title, actions: ControlActions(click: resume))
            Spacer(minLength: CardStyle.gap)
            if hovered || row.isPinned {
                RowButton(id: "pin", symbol: row.isPinned ? "pin.slash" : "pin", help: row.isPinned ? texts.unpinSession : texts.pinSession,
                          action: togglePin)
            }
            if !inHistory {
                RowButton(id: "resume", symbol: "play", help: texts.resume, action: resume)
            }
        }
        .padding(.horizontal, CardStyle.tiny)
        .padding(.vertical, 3)
        .background(RoundedRectangle(cornerRadius: 5).fill(hovered ? Color.primary.opacity(0.08) : .clear))
        .onHover { hovered = $0 }
        .help(row.tip)
        .contextMenu {
            Button(texts.resume, action: resume)
            Button(row.isPinned ? texts.unpinSession : texts.pinSession, action: togglePin)
        }
        .control("recent:\(row.sessionId)", text: row.title,
                 model: ["Row.Title": .string(row.title), "Row.IsPinned": .bool(row.isPinned),
                         "Row.Details": .string(row.details), "Row.SessionId": .string(row.sessionId),
                         "Row.Cwd": .string(row.cwd), "Row.LocalFolder": .of(row.localFolder)],
                 actions: ControlActions(click: resume, hover: { hovered = $0 }))
    }
}
