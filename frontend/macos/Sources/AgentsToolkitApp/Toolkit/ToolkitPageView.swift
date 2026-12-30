import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md): the help, the switch (ticking it opens the first
/// merge in its sheet), what the toolkit holds and when it last checked, the conflicts that wait with Resolve…, which
/// opens them in the sheet (ToolkitMergeSheetView), every subscription with its own box, and the newest changes of its
/// history (docs/toolkit-history/PLAN.md), whose All changes… and Clear history… stand on top.
struct ToolkitPageView: View {
    private static let labelWidth: CGFloat = 130

    let model: ToolkitModel

    var body: some View {
        let texts = model.texts
        let toggle = asyncAction { await model.toggle() }
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.settingsToolkit)
            HelpText(id: "toolkit-help", text: texts.toolkitHelp)
            CheckChoice(id: "toolkit-enable", text: texts.toolkitEnable, isChecked: model.isEnabled,
                        enabled: model.canToggle, toggle: toggle)
            if let error = model.error { HelpText(id: "toolkit-error", text: error, color: .orange) }
            if model.isEnabled {
                VStack(alignment: .leading, spacing: 6) {
                    fact(texts.toolkitEntriesField, model.countsText, id: "toolkit-counts")
                    fact(texts.toolkitLastPassField, model.lastPassText, id: "toolkit-last-pass")
                }
            }
            // The history's buttons stand over whatever grows. What waits for a choice comes first, the history's rows last:
            // a longer list must not push a setting out of sight.
            if model.hasInfo { historyButtons }
            if model.hasConflicts { conflicts }
            subscriptions
            if model.hasInfo { history }
        }
    }

    private var historyButtons: some View {
        let texts = model.texts
        let all: @MainActor () -> Void = { model.openHistory() }
        let clear: @MainActor () -> Void = { model.openClear() }
        return HStack(spacing: 8) {
            Button(texts.toolkitHistoryAll, action: all).disabled(!model.hasHistory)
                .control("toolkit-history-all", text: texts.toolkitHistoryAll, enabled: model.hasHistory,
                         actions: ControlActions(click: model.hasHistory ? all : nil))
            Button(texts.toolkitHistoryClear, action: clear).disabled(!model.hasHistory)
                .control("toolkit-history-clear", text: texts.toolkitHistoryClear, enabled: model.hasHistory,
                         actions: ControlActions(click: model.hasHistory ? clear : nil))
        }
    }

    /// The newest changes of the history (also while the toolkit is off); a row or All changes… opens the sheet,
    /// Clear history… asks first in a sheet (docs/toolkit-history/PLAN.md).
    private var history: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 4) {
            Text(texts.toolkitHistoryField).font(.headline)
            if model.showsHistoryEmpty { HelpText(id: "toolkit-history-empty", text: texts.toolkitHistoryEmpty) }
            VStack(alignment: .leading, spacing: 2) {
                ForEach(model.historyRows) { row in
                    HistoryRowView(row: row) { model.openHistory(row.recordId) }
                }
            }
            .control("toolkit-history-list")
        }
        .padding(.top, 8)
        .control("toolkit-history")
    }

    /// Every subscription of every machine: connected or not; a tick while the toolkit is on opens its merge.
    private var subscriptions: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.toolkitSubscriptionsField).font(.headline)
            ForEach(model.subscriptions) { row in
                CheckChoice(id: row.id, text: row.text, isChecked: row.isChecked,
                            toggle: asyncAction { await model.toggle(row) })
                if let note = row.note {
                    Text(note).font(.caption).foregroundStyle(.orange).padding(.leading, 22)
                        .fixedSize(horizontal: false, vertical: true)
                }
            }
        }
        .padding(.top, 8)
        .control("toolkit-subscriptions")
    }

    private var conflicts: some View {
        let texts = model.texts
        let resolve: @MainActor () -> Void = { model.openResolve() }
        return VStack(alignment: .leading, spacing: 6) {
            Text(texts.toolkitConflictsTitle).font(.headline)
            HelpText(id: "toolkit-conflicts-help", text: texts.toolkitConflictsHelp)
            Text(model.conflictsText).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                .control("toolkit-conflicts-list", text: model.conflictsText)
            Button(texts.toolkitResolve, action: resolve)
                .control("toolkit-resolve", text: texts.toolkitResolve, actions: ControlActions(click: resolve))
        }
        .padding(.top, 8)
        .control("toolkit-conflicts")
    }

    private func fact(_ label: String, _ value: String, id: String) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 8) {
            Text(label).foregroundStyle(.secondary).frame(width: Self.labelWidth, alignment: .leading)
            Text(value).textSelection(.enabled).fixedSize(horizontal: false, vertical: true).control(id, text: value)
        }
    }
}
