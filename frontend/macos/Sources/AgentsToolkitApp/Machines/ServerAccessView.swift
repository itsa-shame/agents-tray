import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The question before an agent starts on a server (`server-access`; docs/server-access/PLAN.md): what of this
/// computer's the server may have for this launch, a box each, the last answer ticked; then Start and Cancel.
struct ServerAccessView: View {
    static let size = NSSize(width: 520, height: 560)

    var instance = "server-access"
    let model: ServerAccessModel

    var body: some View {
        let texts = model.texts
        VStack(spacing: 0) {
            ScrollView {
                VStack(alignment: .leading, spacing: 10) {
                    HelpText(id: "access-intro", text: model.intro, color: .primary)
                    HelpText(id: "access-shared", text: texts.accessShared, color: .orange)
                    section(texts.accessServersField, model.servers)
                    section(texts.accessOtherField, model.others)
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(16)
            }
            Divider()
            HStack {
                Spacer()
                Button(texts.cancel) { model.cancel() }.keyboardShortcut(.cancelAction)
                    .control("access-cancel", text: texts.cancel, actions: ControlActions(click: { model.cancel() }))
                Button(texts.accessConfirm) { model.confirm() }.buttonStyle(.borderedProminent)
                    .keyboardShortcut(.defaultAction)
                    .control("access-confirm", text: texts.accessConfirm,
                             actions: ControlActions(click: { model.confirm() }))
            }
            .padding(12)
        }
        .frame(minWidth: Self.size.width, minHeight: Self.size.height)
        .controlWindow("server-access", instance: instance)
    }

    /// A heading over its choices; nothing without any.
    @ViewBuilder
    private func section(_ title: String, _ choices: [AccessChoice]) -> some View {
        if !choices.isEmpty {
            VStack(alignment: .leading, spacing: 6) {
                Text(title).fontWeight(.semibold)
                ForEach(choices) { choice in
                    CheckChoice(id: choice.id, text: choice.text, isChecked: choice.isChecked, detail: choice.detail) {
                        model.toggle(choice.id)
                    }
                }
            }
            .padding(.top, 6)
        }
    }
}
