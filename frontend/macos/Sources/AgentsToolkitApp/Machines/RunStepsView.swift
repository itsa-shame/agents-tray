import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// A run's steps (setup, update, clean): a mark and a name each (waiting, running, done, passed with a note, failed),
/// the failure worded with its raw detail (with a copy button), then the output of the running (or failed) step behind
/// Show output: its lines coloured by what they say (OutputColorizer), a copy button in its corner, the window's free
/// height in a window of its own (`fillsHeight`). The screen that owns the run puts its result above (U21).
struct RunStepsView: View {
    private static let outputHeight: CGFloat = 140

    let run: RunModel
    let texts: Texts
    var fillsHeight = false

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
                HStack(alignment: .top) {
                    Text(run.failureDetail).font(.system(.caption, design: .monospaced)).foregroundStyle(.secondary)
                        .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                        .frame(maxWidth: .infinity, alignment: .leading)
                    CopyButton(id: "run-failure-copy", tip: texts.copyError, text: run.failureDetail)
                }
            }
        }
        .control("run-failure", text: title,
                 texts: [title, run.failureText, run.failureDetail].filter { !$0.isEmpty })
    }

    private var output: some View {
        ScrollView {
            Text(Self.colored(run.output)).font(.system(.caption, design: .monospaced)).textSelection(.enabled)
                .frame(maxWidth: .infinity, alignment: .leading).padding(6)
        }
        .defaultScrollAnchor(.bottom)
        .frame(minHeight: Self.outputHeight, maxHeight: fillsHeight ? .infinity : Self.outputHeight)
        .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 4))
        .overlay(alignment: .topTrailing) {
            CopyButton(id: "run-output-copy", tip: texts.copyOutput, text: run.output).padding(4)
        }
        .control("run-output", text: run.output)
    }

    /// The output with a colour per kind of line (the system's, so dark and light both read).
    private static func colored(_ output: String) -> AttributedString {
        var colorizer = OutputColorizer()
        var result = AttributedString()
        let lines = output.components(separatedBy: "\n")
        for (index, line) in lines.enumerated() {
            for span in colorizer.next(line) {
                var piece = AttributedString(span.text)
                switch span.kind {
                case .error: piece.foregroundColor = .red
                case .warning: piece.foregroundColor = .orange
                case .success: piece.foregroundColor = .green
                case .quiet: piece.foregroundColor = .secondary
                case .link: piece.foregroundColor = .accentColor
                case .plain: break
                }
                result += piece
            }
            if index < lines.count - 1 { result += AttributedString("\n") }
        }
        return result
    }
}

/// A small copy button: the text to the pasteboard, a tick for a moment.
private struct CopyButton: View {
    let id: String
    let tip: String
    let text: String
    @State private var copied = false

    var body: some View {
        Button {
            copy()
        } label: {
            Image(systemName: copied ? "checkmark" : "doc.on.doc")
        }
        .buttonStyle(.borderless)
        .help(tip)
        .control(id, state: ["tooltip": .string(tip)], actions: ControlActions(click: { copy() }))
    }

    private func copy() {
        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString(text, forType: .string)
        copied = true
        Task { @MainActor in
            try? await Task.sleep(for: .seconds(1.5))
            copied = false
        }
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
