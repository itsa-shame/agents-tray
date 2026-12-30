import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// Settings › Machines › Mutagen (docs/remote-agents/ui.md): the help, the facts of the tray's own Mutagen (version,
/// daemon, program, data folder), and its sessions as a table with Refresh over it: the folder, the server, the status
/// in Mutagen's word, the cycles, and a line of details under each. Facts only, no actions on Mutagen.
struct MutagenPageView: View {
    private static let labelWidth: CGFloat = 130
    private static let serverWidth: CGFloat = 130
    private static let stateWidth: CGFloat = 220
    private static let cyclesWidth: CGFloat = 70

    let model: MutagenModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.settingsMutagen)
            HelpText(id: "mutagen-help", text: texts.mutagenHelp)
            if let error = model.error { HelpText(id: "mutagen-error", text: error, color: .orange) }
            if model.hasInfo {
                VStack(alignment: .leading, spacing: 6) {
                    fact(texts.mutagenVersionField, model.versionText, id: "mutagen-version")
                    fact(texts.mutagenDaemonField, model.daemonText, id: "mutagen-daemon")
                    fact(texts.mutagenProgramField, model.programText, id: "mutagen-program")
                    fact(texts.mutagenDataField, model.dataFolderText, id: "mutagen-data")
                }
                .control("mutagen-facts")
            }
            Text(texts.mutagenSessionsField).font(.headline)
            ToolbarButton(id: "mutagen-refresh", symbol: "arrow.clockwise", tip: texts.mutagenRefresh,
                          action: asyncAction { await model.read() })
            if model.hasNoSessions {
                Text(texts.mutagenNoSessions).foregroundStyle(.secondary)
                    .control("mutagen-empty", text: texts.mutagenNoSessions)
            } else if !model.rows.isEmpty {
                table
            }
        }
    }

    private func fact(_ label: String, _ value: String, id: String) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 8) {
            Text(label).foregroundStyle(.secondary).frame(width: Self.labelWidth, alignment: .leading)
            Text(value).textSelection(.enabled).fixedSize(horizontal: false, vertical: true).control(id, text: value)
        }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(texts.columnFolder).frame(maxWidth: .infinity, alignment: .leading)
                Text(texts.columnServer).frame(width: Self.serverWidth, alignment: .leading)
                Text(texts.columnState).frame(width: Self.stateWidth, alignment: .leading)
                Text(texts.columnCycles).frame(width: Self.cyclesWidth, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            ForEach(model.rows) { row in
                VStack(alignment: .leading, spacing: 2) {
                    HStack {
                        Text(row.folder).lineLimit(1).truncationMode(.head)
                            .frame(maxWidth: .infinity, alignment: .leading)
                        Text(row.server).foregroundStyle(.secondary).lineLimit(1)
                            .frame(width: Self.serverWidth, alignment: .leading)
                        Text(row.status).foregroundStyle(stateColor(row.level)).lineLimit(2)
                            .frame(width: Self.stateWidth, alignment: .leading)
                        Text(row.cycles).foregroundStyle(.secondary)
                            .frame(width: Self.cyclesWidth, alignment: .leading)
                    }
                    Text(row.detail).font(.caption).foregroundStyle(.secondary).textSelection(.enabled)
                        .fixedSize(horizontal: false, vertical: true)
                        .control("detail", text: row.detail)
                }
                .padding(.horizontal, 6).padding(.vertical, 4)
                .control(row.id, text: row.folder,
                         model: ["Folder": .string(row.folder), "Server": .string(row.server),
                                 "Status": .string(row.status), "Level": .string(row.level.wireName),
                                 "Cycles": .string(row.cycles), "Detail": .string(row.detail)])
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("mutagen-sessions")
    }
}
