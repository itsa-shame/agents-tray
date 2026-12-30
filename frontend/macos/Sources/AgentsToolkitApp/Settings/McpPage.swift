import AgentsToolkitPresentation
import SwiftUI

/// Settings › Agents › MCP server (docs/mcp-tokens/PLAN.md): the tokens that say what agents may do with other agents
/// through the tray's own MCP server (+ − ✎ and the two copies; "+", ✎ and a double click open the token's sheet,
/// TokenSheetView).
struct McpPage: View {
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            HelpText(id: "mcp-help", text: texts.mcpHelp)
            PageHeading(text: texts.tokensField, isMatch: model.isHit(SettingsKey.mcp))
            HStack(spacing: 2) {
                ToolbarButton(id: "tokens-add", symbol: "plus", tip: texts.addToken) { model.addToken() }
                ToolbarButton(id: "tokens-remove", symbol: "minus", tip: texts.removeToken,
                              enabled: model.canEditToken) { model.removeToken() }
                ToolbarButton(id: "tokens-edit", symbol: "pencil", tip: texts.editToken,
                              enabled: model.canEditToken) { model.editToken() }
                copyButton("tokens-copy", texts.copyToken, tip: texts.copyToken, entry: false)
                copyButton("tokens-copy-entry", texts.copyTokenEntry, tip: texts.copyTokenEntryHelp, entry: true)
                Text(model.tokenNote).font(.caption).foregroundStyle(.secondary)
                    .control("tokens-note", text: model.tokenNote)
            }
            table
            HelpText(id: "tokens-help", text: texts.tokensHelp)
        }
    }

    private func copyButton(_ id: String, _ text: String, tip: String, entry: Bool) -> some View {
        Button(text) { model.copyToken(entry: entry) }
            .buttonStyle(.link).padding(.horizontal, 6).disabled(!model.canCopyToken).help(tip)
            .control(id, text: text, enabled: model.canCopyToken, state: ["tooltip": .string(tip)],
                     actions: ControlActions(click: { model.copyToken(entry: entry) }))
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            if model.tokenRows.isEmpty {
                Text(texts.noTokens).foregroundStyle(.tertiary).frame(maxWidth: .infinity).padding(.vertical, 28)
                    .control("tokens-empty", text: texts.noTokens)
            } else {
                HStack {
                    Text(texts.columnName).frame(width: 140, alignment: .leading)
                    Text(texts.columnTokenRights).frame(width: 190, alignment: .leading)
                    Text(texts.columnTokenSubscriptions).frame(maxWidth: .infinity, alignment: .leading)
                }
                .font(.caption).foregroundStyle(.secondary).padding(6)
                Divider()
                ForEach(model.tokenRows) { row in TokenTableRow(row: row, model: model) }
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("tokens-rows")
    }
}

private struct TokenTableRow: View {
    let row: TokenRow
    let model: SettingsModel

    var body: some View {
        HStack {
            Text(row.name).fontWeight(row.isSelected ? .semibold : .regular).lineLimit(1)
                .frame(width: 140, alignment: .leading)
                .control("name", text: row.name)
            Text(row.rights).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
                .frame(width: 190, alignment: .leading)
                .control("rights", text: row.rights)
            Text(row.subscriptions).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
                .frame(maxWidth: .infinity, alignment: .leading)
                .control("subscriptions", text: row.subscriptions)
        }
        .padding(.horizontal, 6).padding(.vertical, 3)
        .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
        .contentShape(Rectangle())
        .onTapGesture(count: 2) { model.editToken(row.id) }
        .onTapGesture { model.selectToken(row.id) }
        .control(row.rowId, text: row.name,
                 model: ["Name": .string(row.name), "Rights": .string(row.rights),
                         "Subscriptions": .string(row.subscriptions), "IsSelected": .bool(row.isSelected)],
                 actions: ControlActions(click: { model.selectToken(row.id) }, doubleClick: { model.editToken(row.id) }))
    }
}
