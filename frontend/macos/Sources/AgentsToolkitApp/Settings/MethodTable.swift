import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The Method page's table: Default (Chosen for a subscription) | Name | Version | Plugin, one row per launch method.
/// Every row is as high as one with the "Install Plugin" button, so the rows line up.
struct MethodTable: View {
    let model: SettingsModel

    var body: some View {
        let rows = model.methodRows
        return VStack(spacing: 0) {
            header
            Divider()
            if model.isSearchingApps {
                Text(model.texts.methodSearching).foregroundStyle(.secondary)
                    .padding(.horizontal, MethodColumns.padding).frame(height: MethodColumns.rowHeight)
                    .control("method-searching", text: model.texts.methodSearching)
            }
            ForEach(rows) { row in
                if row.id != rows.first?.id { Divider().opacity(0.5) }
                MethodRowView(model: model, row: row)
            }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("method-apps")
    }

    private var header: some View {
        let texts = model.texts
        return HStack(spacing: 0) {
            MethodColumns.cell(width: MethodColumns.choice) { Text(model.methodChoiceColumn) }
            MethodColumns.cell { Text(texts.columnName) }
            MethodColumns.cell(width: MethodColumns.version) { Text(texts.columnVersion) }
            MethodColumns.cell(width: MethodColumns.plugin) { Text(texts.columnPlugin) }
        }
        .font(.caption).foregroundStyle(.secondary).lineLimit(1)
        .padding(.vertical, MethodColumns.headerPadding)
    }
}

/// The table's columns: their widths, the cells' padding and the rows' height (a regular push button and its margin).
enum MethodColumns {
    static let choice: CGFloat = 92
    static let version: CGFloat = 84
    static let plugin: CGFloat = 170
    static let padding: CGFloat = 8
    static let headerPadding: CGFloat = 6
    static let rowHeight: CGFloat = 32
    static let iconSize: CGFloat = 16
    /// Between the restart sign and its text.
    static let signGap: CGFloat = 4

    /// A cell: the column's width (the rest of the row without one), padded, its content leading.
    @MainActor
    static func cell<Content: View>(width: CGFloat? = nil, @ViewBuilder _ content: () -> Content) -> some View {
        content()
            .padding(.horizontal, padding)
            .frame(width: width, alignment: .leading)
            .frame(maxWidth: width == nil ? .infinity : nil, alignment: .leading)
    }
}

/// A launch method's row: the radio, icon, name (and "system"), version choose it (one button; `choose`, `name` and
/// `version` for the test engine); the plugin cell holds the plugin's state, a dash for a terminal, or "Install Plugin"
/// / "Update Plugin". The path is the row's tooltip.
private struct MethodRowView: View {
    let model: SettingsModel
    let row: MethodRow

    var body: some View {
        HStack(spacing: 0) {
            Button(action: choose) { choiceCells }.buttonStyle(.plain)
            MethodColumns.cell(width: MethodColumns.plugin) { pluginCell }
        }
        .frame(height: MethodColumns.rowHeight)
        .help(row.detail)
        .control("method:\(row.id)", text: row.name,
                 model: ["Id": .string(row.id), "Name": .string(row.name), "Tag": .string(row.tag),
                         "Version": .string(row.version), "Detail": .string(row.detail),
                         "IsDefault": .bool(row.isDefault), "IsNone": .bool(row.isNone),
                         "HelperText": .string(row.helperText), "ShowInstall": .bool(row.showInstall),
                         "IsInstalling": .bool(row.isInstalling), "Note": .string(row.note),
                         "IsRestartPending": .bool(row.isRestartPending),
                         "Helper": .string(wireName((row.app?.helper ?? .notNeeded).rawValue))])
    }

    private var choiceCells: some View {
        HStack(spacing: 0) {
            MethodColumns.cell(width: MethodColumns.choice) {
                Image(systemName: row.isDefault ? "largecircle.fill.circle" : "circle")
                    .foregroundStyle(row.isDefault ? Color.accentColor : .secondary)
            }
            .control("choose", state: ["isChecked": .bool(row.isDefault)], actions: ControlActions(click: choose))
            MethodColumns.cell {
                HStack(spacing: 8) {
                    if let app = row.app { AppIconView(app: app, size: MethodColumns.iconSize) }
                    Text(row.name).foregroundStyle(row.isNone ? Color.secondary : Color.primary).lineLimit(1)
                    if row.hasTag { Text(row.tag).font(.caption).foregroundStyle(.tertiary).lineLimit(1) }
                }
            }
            .control("name", text: row.name, actions: ControlActions(click: choose))
            MethodColumns.cell(width: MethodColumns.version) {
                Text(row.version).foregroundStyle(.secondary).lineLimit(1)
            }
            .control("version", text: row.version, actions: ControlActions(click: choose))
        }
        .frame(maxWidth: .infinity, minHeight: MethodColumns.rowHeight, maxHeight: MethodColumns.rowHeight)
        .contentShape(Rectangle())
    }

    @ViewBuilder private var pluginCell: some View {
        if row.showInstall {
            Button(row.installText) { model.installHelper(row.id) }
                .disabled(!row.canInstall)
                .fixedSize()
                .control("install-plugin", text: row.installText, enabled: row.canInstall,
                         actions: ControlActions(click: { model.installHelper(row.id) }))
        } else if row.isRestartPending {
            // The IDE has not loaded the plugin just installed: a yellow sign, the restart asked in the tooltip.
            HStack(spacing: MethodColumns.signGap) {
                Image(systemName: "exclamationmark.triangle.fill").foregroundStyle(Color.yellow)
                Text(row.restartText).foregroundStyle(.secondary).lineLimit(1).truncationMode(.tail)
            }
            .help(row.restartTip)
            .control("plugin-restart", text: row.restartText, state: ["tooltip": .string(row.restartTip)])
        } else if row.hasHelperText {
            Text(row.helperText).foregroundStyle(.secondary).lineLimit(1).truncationMode(.tail)
                .control("plugin-state", text: row.helperText)
        } else {
            Text(verbatim: "—").foregroundStyle(.tertiary)
        }
    }

    private func choose() {
        model.chooseMethod(row.id)
    }
}
