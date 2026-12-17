import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// What a new subscription's form has besides the master's items: the machine's subscriptions as sources of skills,
/// rules and MCP servers with what the ticked ones would copy, and Connect to common memory: the Add subscription
/// window's (`add-subscription`).
struct NewFolderExtrasView: View {
    let prefix: String
    let extras: NewFolderExtras
    let texts: Texts

    var body: some View {
        if extras.hasSources {
            VStack(alignment: .leading, spacing: 4) {
                Text(texts.addSourcesField)
                ForEach(extras.sources) { source in
                    CheckChoice(id: source.controlId, text: source.text, isChecked: source.isChecked) {
                        extras.toggleSource(source.id)
                    }
                }
                Text(texts.addSourcesHelp).font(.callout).foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
                if extras.hasPreview {
                    Text(texts.addSourcesPreviewField)
                    Text(extras.previewText).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                        .fixedSize(horizontal: false, vertical: true)
                        .control("\(prefix)-sources-preview", text: extras.previewText)
                }
                if extras.showsNothing { HelpText(id: "\(prefix)-sources-nothing", text: texts.addSourcesNothing) }
            }
            .control("\(prefix)-sources")
        }
        if extras.showsMemory {
            CheckChoice(id: "\(prefix)-memory", text: texts.memoryConnect, isChecked: extras.connectMemory) {
                extras.toggleMemory()
            }
        }
    }
}
