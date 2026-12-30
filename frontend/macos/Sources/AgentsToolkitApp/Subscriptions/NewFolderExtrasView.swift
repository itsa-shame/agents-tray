import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// What a new subscription's folder form has besides the master's items: Connect to common memory (this computer's)
/// and Connect to shared toolkit (while the toolkit is on); the Add subscription window's (`add-subscription`).
struct NewFolderExtrasView: View {
    let prefix: String
    let extras: NewFolderExtras
    let texts: Texts

    var body: some View {
        if extras.showsMemory {
            CheckChoice(id: "\(prefix)-memory", text: texts.memoryConnect, isChecked: extras.connectMemory) {
                extras.toggleMemory()
            }
        }
        if extras.showsToolkit {
            CheckChoice(id: "\(prefix)-toolkit", text: texts.toolkitConnect, isChecked: extras.connectToolkit) {
                extras.toggleToolkit()
            }
        }
    }
}
