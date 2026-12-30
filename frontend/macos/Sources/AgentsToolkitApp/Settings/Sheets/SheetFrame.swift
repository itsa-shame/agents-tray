import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A sheet over the settings window (docs/settings-sheets/PLAN.md, decision 1): the title, the path of steps (the
/// current one strong, those behind ticked), the step's page, the busy line, then Back on the left and the step's
/// action and Cancel / Close on the right. Esc closes it as Cancel does. Its controls belong to the settings window.
struct SheetFrame: View {
    static let width: CGFloat = 640
    static let height: CGFloat = 488
    private static let padding: CGFloat = 20

    let sheet: any SettingsSheet
    let model: SettingsModel

    var body: some View {
        // A sheet that closed draws nothing while the system takes its window away, so its controls are gone at once.
        if model.sheet === sheet { card }
    }

    private var card: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 0) {
            Text(sheet.title).font(.title3.weight(.semibold)).lineLimit(2)
                .control("sheet-title", text: sheet.title)
                .padding([.horizontal, .top], Self.padding)
            if sheet.hasSteps {
                steps.padding(.horizontal, Self.padding).padding(.top, 10)
            }
            SheetBody(sheet: sheet, model: model)
                .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
                .padding(.horizontal, Self.padding).padding(.vertical, 14)
            if let busy = sheet.busyText {
                HStack(spacing: 8) {
                    ProgressView().controlSize(.small)
                    Text(busy).font(.callout).foregroundStyle(.secondary)
                }
                .control("sheet-busy", text: busy)
                .padding(.horizontal, Self.padding).padding(.bottom, 8)
            }
            Divider()
            footer(texts).padding(.horizontal, Self.padding).padding(.vertical, 12)
        }
        // The size it opens with is the least; the window's edges make it bigger (SettingsSheetPresenter).
        .frame(minWidth: Self.width, maxWidth: .infinity, minHeight: Self.height, maxHeight: .infinity)
        .control(sheet.cardId, text: sheet.title)
    }

    private var steps: some View {
        HStack(spacing: 18) {
            ForEach(sheet.steps) { step in SheetStepView(step: step, go: { sheet.go(to: step.key) }) }
            Spacer(minLength: 0)
        }
        .control("sheet-steps")
    }

    private func footer(_ texts: Texts) -> some View {
        HStack {
            if sheet.hasSteps {
                Button(texts.back) { sheet.back() }.disabled(!sheet.canGoBack)
                    .control("sheet-back", text: texts.back, enabled: sheet.canGoBack,
                             actions: ControlActions(click: { sheet.back() }))
            }
            Spacer()
            Button(sheet.closeText) { sheet.close() }
                .keyboardShortcut(.cancelAction)
                .control("sheet-close", text: sheet.closeText, actions: ControlActions(click: { sheet.close() }))
            if let primary = sheet.primaryText {
                Button(primary) { sheet.primary() }
                    .keyboardShortcut(.defaultAction)
                    .disabled(!sheet.canPrimary)
                    .control(sheet.primaryId, text: primary, enabled: sheet.canPrimary,
                             state: ["kind": .string("Accent")], actions: ControlActions(click: { sheet.primary() }))
            }
        }
    }
}

/// A step on the path: its number (a tick once done) and name; a click goes to it where the sheet allows.
private struct SheetStepView: View {
    let step: SheetStep
    let go: @MainActor () -> Void

    var body: some View {
        let label = HStack(spacing: 6) {
            ZStack {
                Circle().fill(step.isCurrent ? Color.accentColor : Color.secondary.opacity(0.2))
                    .frame(width: 20, height: 20)
                if step.isDone {
                    Image(systemName: "checkmark").font(.caption2.weight(.bold)).foregroundStyle(Color.accentColor)
                } else {
                    Text("\(step.position)").font(.caption.weight(.semibold))
                        .foregroundStyle(step.isCurrent ? Color.white : .secondary)
                }
            }
            Text(step.name).fontWeight(step.isCurrent ? .semibold : .regular)
                .foregroundStyle(step.isAhead ? .secondary : .primary)
        }
        Group {
            if step.canGo {
                Button(action: go) { label.contentShape(Rectangle()) }.buttonStyle(.plain)
            } else {
                label
            }
        }
        .control(step.id, text: step.name,
                 model: ["Key": .string(step.key), "Position": .of(step.position), "Name": .string(step.name),
                         "IsCurrent": .bool(step.isCurrent), "IsDone": .bool(step.isDone)],
                 actions: ControlActions(click: step.canGo ? go : nil))
    }
}

/// The step's page of each kind of sheet.
private struct SheetBody: View {
    let sheet: any SettingsSheet
    let model: SettingsModel

    var body: some View {
        switch sheet {
        case let importing as MemoryImportSheet: MemoryImportSheetView(sheet: importing)
        case let toolkit as ToolkitMergeSheet: ToolkitMergeSheetView(sheet: toolkit, texts: model.texts)
        case let history as ToolkitHistorySheet: ToolkitHistorySheetView(sheet: history, texts: model.texts)
        case let clear as ToolkitClearSheet: ToolkitClearSheetView(sheet: clear, texts: model.texts)
        case let config as ConfigurationSheet: ConfigurationSheetView(sheet: config, model: model)
        case let sync as SyncSheet: SyncSheetView(sheet: sync, model: model)
        case let subscription as SubscriptionSheet: SubscriptionSheetView(sheet: subscription, model: model)
        case let token as TokenSheet: TokenSheetView(sheet: token, texts: model.texts)
        case let versions as VersionsSheet: VersionsSheetView(sheet: versions, model: model)
        case let update as UpdateSheet: UpdateSheetView(sheet: update)
        case let patterns as PatternsSheet: PatternsSheetView(sheet: patterns)
        default: EmptyView()
        }
    }
}
