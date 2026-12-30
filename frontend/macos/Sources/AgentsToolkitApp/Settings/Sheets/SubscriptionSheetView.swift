import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A subscription's sheet (SubscriptionSheet): its name; for one of this computer its browser profile (the settings'
/// own select, Open browser and New profile, drafted like the page was) and its switch of the common memory with what
/// it does; the refusal of a rename or of the switch. Return in the name saves.
struct SubscriptionSheetView: View {
    @Bindable var sheet: SubscriptionSheet
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        ScrollView {
            VStack(alignment: .leading, spacing: 12) {
                VStack(alignment: .leading, spacing: 4) {
                    Text(texts.addName)
                    FillField(id: "subscription-name", placeholder: "", text: $sheet.name) { sheet.primary() }
                }
                if sheet.isLocal {
                    BrowserProfileRow(prefix: "subscriptions", texts: texts, options: model.browserOptions,
                                      selected: model.selectedBrowserOption, help: model.browserHelp,
                                      hasNoBrowsers: model.hasNoBrowsers, canCreate: model.canCreateBrowserProfile,
                                      open: (model.canOpenBrowser, { model.openBrowser() }),
                                      choose: { model.chooseBrowserProfile($0) }, create: { model.newBrowserProfile() })
                        .control("subscriptions-browser")
                    VStack(alignment: .leading, spacing: 4) {
                        CheckChoice(id: "subscriptions-memory-connect", text: texts.memoryConnect,
                                    isChecked: sheet.connectMemory) { sheet.toggleMemory() }
                        HelpText(id: "subscriptions-memory-help", text: sheet.memoryHelp)
                    }
                    .control("subscriptions-memory")
                }
                if let error = sheet.error { HelpText(id: "subscription-error", text: error, color: .red) }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }
}
