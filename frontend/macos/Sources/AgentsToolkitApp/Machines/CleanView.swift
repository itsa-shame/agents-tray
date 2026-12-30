import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A clean's choices, run and result (decision 21, U10): what goes, "Also remove:" with the three kinds of data (all
/// ticked; unticking says what stays, in orange), the button that names the server, then the result above the steps
/// (U21). In the Clean window and, for Clean first, inside Add machine's check.
struct CleanContentView: View {
    let model: CleanMachineModel
    /// Inside Add machine (Clean first): no window of its own around it.
    var inPlace = false

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            HelpText(id: "clean-intro", text: model.intro, color: .primary)
            if model.isChoosing { choices } else { outcome }
        }
        .padding(inPlace ? 10 : 0)
        .background(inPlace ? Color.secondary.opacity(0.08) : .clear, in: RoundedRectangle(cornerRadius: 6))
    }

    private var choices: some View {
        let texts = model.texts
        let clean = asyncAction { await model.clean() }
        return VStack(alignment: .leading, spacing: 6) {
            Text(texts.cleanDataField).fontWeight(.semibold)
            CheckChoice(id: "clean-sign-ins", text: texts.cleanSignIns, isChecked: model.signIns) { model.toggleSignIns() }
            CheckChoice(id: "clean-transcripts", text: texts.cleanTranscripts, isChecked: model.transcripts) {
                model.toggleTranscripts()
            }
            CheckChoice(id: "clean-projects", text: texts.cleanProjects, isChecked: model.projects) {
                model.toggleProjects()
            }
            if model.removesAccount {
                HelpText(id: "clean-all-note", text: texts.cleanAllNote)
            } else {
                HelpText(id: "clean-keep-note", text: texts.cleanKeepNote, color: .orange)
            }
            Button(model.buttonText, role: .destructive, action: clean)
                .buttonStyle(.borderedProminent).tint(.red)
                .control("clean-confirm", text: model.buttonText, actions: ControlActions(click: clean))
        }
    }

    private var outcome: some View {
        let texts = model.texts
        let cancel = asyncAction { await model.cancelRun() }
        return VStack(alignment: .leading, spacing: 8) {
            if model.hasResult {
                Text(model.resultText).font(.headline).foregroundStyle(.green)
                    .fixedSize(horizontal: false, vertical: true)
                    .control("clean-result", text: model.resultText)
            }
            if model.hasKept { HelpText(id: "clean-kept", text: model.keptText) }
            RunStepsView(run: model.run, texts: texts, fillsHeight: true)
            if model.run.isRunning {
                Button(model.run.isCancelling ? texts.cancelling : texts.cancel, action: cancel)
                    .disabled(!model.run.canCancel)
                    .control("clean-cancel-run", text: texts.cancel, enabled: model.run.canCancel,
                             actions: ControlActions(click: cancel))
            }
        }
    }
}

/// The Clean window (`clean-machine`) of a stored server: the clean's content and Cancel (Close once it started).
struct CleanWindowView: View {
    static let size = NSSize(width: 600, height: 560)

    var instance = "clean-machine"
    let model: CleanMachineModel
    let close: @MainActor () -> Void

    var body: some View {
        let texts = model.texts
        let closeText = model.isChoosing ? texts.cancel : texts.close
        VStack(spacing: 0) {
            ScrollView {
                CleanContentView(model: model).frame(maxWidth: .infinity, alignment: .leading).padding(16)
            }
            Divider()
            HStack {
                Spacer()
                if !model.run.isRunning {
                    Button(closeText, action: close).keyboardShortcut(.cancelAction)
                        .control("clean-close", text: closeText, actions: ControlActions(click: close))
                }
            }
            .padding(12)
        }
        .frame(minWidth: Self.size.width, minHeight: Self.size.height)
        .controlWindow("clean-machine", instance: instance)
    }
}
