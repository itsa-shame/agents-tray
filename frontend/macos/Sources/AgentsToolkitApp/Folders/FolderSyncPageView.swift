import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// Settings › Machines › Folder sync (docs/remote-agents/ui.md): the help, the server whose folders show (a select),
/// "+" (a folder picked, its review, mapped) and "−" (the selected mapping ended, keeping or deleting the copy), the
/// table (the folder here, its state, when its files were last synchronized and from which side), and the selected
/// mapping's details. Without a server: where one is added.
struct FolderSyncPageView: View {
    private static let stateWidth: CGFloat = 160
    private static let syncedWidth: CGFloat = 240

    @Bindable var model: FolderSyncModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.settingsFolderSync)
            HelpText(id: "folders-help", text: texts.machineFoldersHelp)
            if model.hasServers {
                HStack {
                    Text(texts.machineSelectField)
                    ChoiceSelect(id: "folder-sync-machine", options: model.machineOptions, selected: model.selectedMachine,
                                 choose: { model.select($0) })
                }
                if !model.machineNote.isEmpty {
                    HelpText(id: "folder-sync-machine-note", text: model.machineNote, color: .orange)
                }
                folders
            } else {
                HelpText(id: "folder-sync-no-servers", text: texts.folderSyncNoServers)
                Button(texts.folderSyncOpenMachines) { model.openMachines() }.buttonStyle(.link)
                    .control("folder-sync-machines", text: texts.folderSyncOpenMachines,
                             actions: ControlActions(click: { model.openMachines() }))
            }
        }
    }

    @ViewBuilder private var folders: some View {
        let texts = model.texts
        Text(texts.machineFoldersField).font(.headline)
        HStack(spacing: 2) {
            ToolbarButton(id: "folders-add", symbol: "plus", tip: texts.addFolderMapping, enabled: model.canMapFolder,
                          action: asyncAction { await model.addFolder() })
            ToolbarButton(id: "folders-unmap", symbol: "minus", tip: texts.unmapFolder,
                          enabled: model.details.hasFolder, action: asyncAction { await model.unmapFolder() })
        }
        if model.hasNoFolders {
            Text(texts.noFolders).foregroundStyle(.secondary).control("folders-empty", text: texts.noFolders)
        } else {
            table
        }
        if model.details.hasFolder { FolderDetailsView(model: model.details, openPatterns: { model.openPatterns() }) }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(texts.columnLocalFolder).frame(maxWidth: .infinity, alignment: .leading)
                Text(texts.columnState).frame(width: Self.stateWidth, alignment: .leading)
                Text(texts.columnSynced).frame(width: Self.syncedWidth, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            ForEach(model.rows) { row in
                HStack {
                    Text(row.localFolder).lineLimit(1).truncationMode(.head)
                        .frame(maxWidth: .infinity, alignment: .leading)
                    Text(row.state).foregroundStyle(stateColor(row.level)).lineLimit(2)
                        .frame(width: Self.stateWidth, alignment: .leading)
                    Text(row.synced).foregroundStyle(.secondary).lineLimit(1)
                        .frame(width: Self.syncedWidth, alignment: .leading)
                }
                .help("\(row.localFolder)\n\(row.serverFolder)\n\(row.state)\n\(row.synced)")
                .padding(.horizontal, 6).padding(.vertical, 3)
                .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
                .contentShape(Rectangle())
                .onTapGesture { model.selectFolder(row.localFolder) }
                .control(row.id, text: row.localFolder,
                         model: ["LocalFolder": .string(row.localFolder), "ServerFolder": .string(row.serverFolder),
                                 "State": .string(row.state), "Level": .string(row.level.wireName),
                                 "Synced": .string(row.synced), "IsSelected": .bool(row.isSelected)],
                         actions: ControlActions(click: { model.selectFolder(row.localFolder) }))
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("folders-rows")
    }
}
