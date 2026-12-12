import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The selected server's folders: "+" (a folder picked, its review, mapped) and "−" (the selected mapping ended,
/// keeping or deleting the copy), the table (the folder here, its copy there, the state), and the selected mapping's
/// details.
struct MachineFoldersView: View {
    let model: MachinesPageModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 8) {
            Text(texts.machineFoldersField).font(.headline)
            HStack(spacing: 2) {
                ToolbarButton(id: "folders-add", symbol: "plus", tip: texts.addFolderMapping, enabled: model.canMapFolder,
                              action: asyncAction { await model.addFolder() })
                ToolbarButton(id: "folders-unmap", symbol: "minus", tip: texts.unmapFolder,
                              enabled: model.folderDetails.hasFolder, action: asyncAction { await model.unmapFolder() })
            }
            if model.hasNoFolders {
                Text(texts.noFolders).foregroundStyle(.secondary).control("folders-empty", text: texts.noFolders)
            } else {
                table
            }
            HelpText(id: "folders-help", text: texts.machineFoldersHelp)
            if model.folderDetails.hasFolder { FolderDetailsView(model: model.folderDetails) }
        }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(texts.columnLocalFolder).frame(maxWidth: .infinity, alignment: .leading)
                Text(texts.columnServerFolder).frame(maxWidth: .infinity, alignment: .leading)
                Text(texts.columnState).frame(width: 200, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            ForEach(model.folderRows) { row in
                HStack {
                    Text(row.localFolder).lineLimit(1).truncationMode(.head)
                        .frame(maxWidth: .infinity, alignment: .leading)
                    Text(row.serverFolder).foregroundStyle(.secondary).lineLimit(1).truncationMode(.head)
                        .frame(maxWidth: .infinity, alignment: .leading)
                    Text(row.state).foregroundStyle(stateColor(row.level)).lineLimit(2)
                        .frame(width: 200, alignment: .leading)
                }
                .help("\(row.localFolder)\n\(row.serverFolder)\n\(row.state)")
                .padding(.horizontal, 6).padding(.vertical, 3)
                .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
                .contentShape(Rectangle())
                .onTapGesture { model.selectFolder(row.localFolder) }
                .control(row.id, text: row.localFolder,
                         model: ["LocalFolder": .string(row.localFolder), "ServerFolder": .string(row.serverFolder),
                                 "State": .string(row.state), "Level": .string(row.level.wireName),
                                 "IsSelected": .bool(row.isSelected)],
                         actions: ControlActions(click: { model.selectFolder(row.localFolder) }))
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("folders-rows")
    }
}
