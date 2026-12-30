import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A server's update in its sheet (UpdateSheet): what Update does, why the server needs it, then the run's steps and
/// what it did. The run is the Machines page's own, so the sheet shows it again when it opens during or after one.
struct UpdateSheetView: View {
    let sheet: UpdateSheet

    var body: some View {
        let page = sheet.page
        let texts = page.texts
        ScrollView {
            VStack(alignment: .leading, spacing: 8) {
                HelpText(id: "update-sheet-help", text: texts.updateSheetHelp)
                if !page.updateHelp.isEmpty {
                    HelpText(id: "update-sheet-reason", text: page.updateHelp, color: .orange)
                }
                if page.showsUpdate { RunStepsView(run: page.updateRun, texts: texts) }
                if page.hasUpdateDone {
                    Text(page.updateDoneText).fontWeight(.semibold).foregroundStyle(.green)
                        .control("machine-update-done", text: page.updateDoneText)
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }
}
