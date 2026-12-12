import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// A run's steps (setup, update, clean): a mark and a name each (waiting, running, done, passed with a note, failed),
/// the failure worded with its raw detail, then the output of the running (or failed) step behind Show output. The
/// screen that owns the run puts its result above (U21).
struct RunStepsView: View {
    private static let outputHeight: CGFloat = 140

    let run: RunModel
    let texts: Texts

    var body: some View {
        VStack(alignment: .leading, spacing: 6) {
            VStack(alignment: .leading, spacing: 3) {
                ForEach(run.rows) { row in StepLine(row: row) }
            }
            .control("run-steps")
            if let title = run.failureTitle { failure(title) }
            if run.hasOutput {
                Button(run.outputToggleText) { run.toggleOutput() }.buttonStyle(.link)
                    .control("run-output-toggle", text: run.outputToggleText,
                             state: ["isChecked": .bool(run.outputShown)],
                             actions: ControlActions(click: { run.toggleOutput() }))
                if run.outputShown { output }
            }
        }
    }

    private func failure(_ title: String) -> some View {
        VStack(alignment: .leading, spacing: 3) {
            Text(title).fontWeight(.semibold).foregroundStyle(.red)
            if !run.failureText.isEmpty { Text(run.failureText).fixedSize(horizontal: false, vertical: true) }
            if !run.failureDetail.isEmpty {
                Text(run.failureDetail).font(.system(.caption, design: .monospaced)).foregroundStyle(.secondary)
                    .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
            }
        }
        .control("run-failure", text: title,
                 texts: [title, run.failureText, run.failureDetail].filter { !$0.isEmpty })
    }

    private var output: some View {
        ScrollView {
            Text(run.output).font(.system(.caption, design: .monospaced)).textSelection(.enabled)
                .frame(maxWidth: .infinity, alignment: .leading).padding(6)
        }
        .defaultScrollAnchor(.bottom)
        .frame(height: Self.outputHeight)
        .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 4))
        .control("run-output", text: run.output)
    }
}

/// A step's line: its mark, its name (the current one strong) and the note of a skipped or unavailable one.
private struct StepLine: View {
    let row: RunStepRow

    var body: some View {
        HStack(spacing: 6) {
            mark.frame(width: 16, height: 16)
            Text(row.name).fontWeight(row.isCurrent ? .semibold : .regular)
                .foregroundStyle(row.isWaiting ? .secondary : .primary)
            if !row.note.isEmpty { Text(row.note).font(.callout).foregroundStyle(.secondary) }
        }
        .control("run-step:\(row.key)", text: row.name, model: model)
    }

    @ViewBuilder private var mark: some View {
        if row.isRunning {
            ProgressView().controlSize(.small)
        } else if row.isDone {
            Image(systemName: "checkmark.circle.fill").foregroundStyle(.green)
        } else if row.isFailed {
            Image(systemName: "xmark.circle.fill").foregroundStyle(.red)
        } else if row.isPassed {
            Image(systemName: "minus.circle").foregroundStyle(.secondary)
        } else {
            Image(systemName: "circle").foregroundStyle(.tertiary)
        }
    }

    /// What the specs read (RunStepRow, docs/testing/harness/remote.md): the key, the name, the state as C#'s StepState
    /// member names it (absent while the step waits), the note, whether it is current.
    private var model: [String: ControlValue] {
        var values: [String: ControlValue] = ["Key": .string(row.key), "Name": .string(row.name),
                                             "Note": .string(row.note), "IsCurrent": .bool(row.isCurrent)]
        if let state = row.state {
            values["State"] = .string(state.rawValue.prefix(1).uppercased() + state.rawValue.dropFirst())
        }
        return values
    }
}
