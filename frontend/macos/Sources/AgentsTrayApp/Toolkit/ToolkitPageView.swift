import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md): the help, the switch (ticking it opens the first
/// merge in its sheet), what the toolkit holds and when it last checked, every subscription with its own box, and the
/// conflicts that wait with Resolve…, which opens them in the sheet (ToolkitMergeSheetView).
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
            subscriptions
            if model.hasConflicts { conflicts }
        }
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
