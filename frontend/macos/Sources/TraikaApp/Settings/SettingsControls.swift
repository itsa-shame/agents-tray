import SwiftUI
import TraikaPresentation
import TraikaProtocol

/// The value a select's option carries for the test engine: the C# enum member's name (`Ru`, `Claude`, `WinGet`), as
/// the specs choose it.
func wireName(_ raw: String) -> String {
    raw.prefix(1).uppercased() + raw.dropFirst()
}

/// A select: a pop-up of options, registered with its options and the chosen value (`select-option:<value>`).
struct ChoiceSelect: View {
    let id: String
    let options: [(value: String, text: String)]
    let selected: String?
    let choose: @MainActor (String) -> Void
    var label = ""
    var enabled = true
    /// As wide as its longest option; false: as wide as its place, a long option cut (Add machine's public keys).
    var fitsOptions = true

    var body: some View {
        Picker(label, selection: Binding(get: { selected ?? "" }, set: { choose($0) })) {
            if selected == nil || !options.contains(where: { $0.value == selected }) { Text("").tag("") }
            ForEach(options, id: \.value) { option in Text(option.text).tag(option.value) }
        }
        .labelsHidden()
        .fixedSize(horizontal: fitsOptions, vertical: fitsOptions)
        .frame(maxWidth: fitsOptions ? nil : .infinity, alignment: .leading)
        .disabled(!enabled)
        .control(id, text: options.first { $0.value == selected }?.text, enabled: enabled,
                 state: ["selectedValue": .of(selected)],
                 actions: ControlActions(options: options, select: choose))
    }
}

/// A button that offers options and acts on the chosen one ("Add flag…", "New configuration…"): a select for the engine.
struct MenuSelect: View {
    let id: String
    let title: String
    let options: [(value: String, text: String)]
    var tip = ""
    var symbol: String?
    var enabled = true
    let choose: @MainActor (String) -> Void

    var body: some View {
        Menu {
            ForEach(options, id: \.value) { option in Button(option.text) { choose(option.value) } }
        } label: {
            if let symbol { Image(systemName: symbol) } else { Text(title) }
        }
        .menuIndicator(symbol == nil ? .visible : .hidden)
        .fixedSize()
        .disabled(!enabled)
        .help(tip.isEmpty ? title : tip)
        .control(id, text: title, enabled: enabled, state: ["tooltip": .string(tip.isEmpty ? title : tip)],
                 actions: ControlActions(options: options, select: choose))
    }
}

/// A radio choice: a row with the system's radio and a text (and a detail under it).
struct RadioChoice: View {
    let id: String
    let text: String
    var detail = ""
    let isChecked: Bool
    var enabled = true
    var detailLines: Int? = 1
    let choose: @MainActor () -> Void

    var body: some View {
        Button(action: choose) {
            HStack(alignment: .firstTextBaseline, spacing: 6) {
                Image(systemName: isChecked ? "largecircle.fill.circle" : "circle")
                    .foregroundStyle(isChecked ? Color.accentColor : .secondary)
                VStack(alignment: .leading, spacing: 1) {
                    Text(text)
                    if !detail.isEmpty {
                        // A path keeps one line, cut in the middle; a sentence (detailLines nil) wraps.
                        Text(detail).font(.caption).foregroundStyle(.secondary).lineLimit(detailLines)
                            .truncationMode(.middle).fixedSize(horizontal: false, vertical: detailLines == nil)
                    }
                }
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .disabled(!enabled)
        .control(id, text: text, texts: [text, detail], enabled: enabled,
                 state: ["isChecked": .bool(isChecked), "detail": .string(detail)],
                 actions: ControlActions(click: choose))
    }
}

/// A check box.
struct CheckChoice: View {
    let id: String
    let text: String
    let isChecked: Bool
    var enabled = true
    /// A line under the text; none when empty.
    var detail = ""
    let toggle: @MainActor () -> Void

    var body: some View {
        Toggle(isOn: Binding(get: { isChecked }, set: { _ in toggle() })) {
            VStack(alignment: .leading, spacing: 1) {
                Text(text)
                if !detail.isEmpty {
                    Text(detail).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
                }
            }
        }
            .toggleStyle(.checkbox)
            .disabled(!enabled)
            .control(id, text: text, texts: detail.isEmpty ? [text] : [text, detail], enabled: enabled,
                     state: ["isChecked": .bool(isChecked), "detail": .string(detail)],
                     actions: ControlActions(click: toggle, toggle: { value in if value != isChecked { toggle() } }))
    }
}

/// A help line under a control.
struct HelpText: View {
    let id: String
    let text: String
    var color: Color = .secondary

    var body: some View {
        Text(text).font(.callout).foregroundStyle(color).fixedSize(horizontal: false, vertical: true)
            .textSelection(.enabled)
            .control(id, text: text)
    }
}

/// A page's title (subtitle size), marked when the search hits it.
struct PageHeading: View {
    let text: String
    var id: String?
    var isMatch = false

    var body: some View {
        let heading = Text(text).font(.title3.weight(.semibold))
            .padding(.horizontal, isMatch ? 3 : 0)
            .background(isMatch ? Color.accentColor.opacity(0.25) : .clear, in: RoundedRectangle(cornerRadius: 3))
        if let id {
            heading.control(id, text: text, state: ["isMatch": .bool(isMatch)])
        } else {
            heading
        }
    }
}

/// A small toolbar button of a table ("+ − ✎ ⧉").
struct ToolbarButton: View {
    let id: String
    let symbol: String
    let tip: String
    var enabled = true
    let action: @MainActor () -> Void

    var body: some View {
        Button(action: action) { Image(systemName: symbol).frame(width: 18, height: 16) }
            .buttonStyle(.borderless)
            .disabled(!enabled)
            .help(tip)
            .control(id, enabled: enabled, state: ["tooltip": .string(tip)], actions: ControlActions(click: action))
    }
}

/// A text box registered for the engine's `fill`.
struct FillField: View {
    let id: String
    let placeholder: String
    @Binding var text: String
    var secure = false
    var submit: @MainActor () -> Void = {}

    var body: some View {
        Group {
            if secure {
                SecureField(placeholder, text: $text)
            } else {
                TextField(placeholder, text: $text)
            }
        }
        .textFieldStyle(.roundedBorder)
        .onSubmit(submit)
        .control(id, text: secure ? nil : text, state: ["placeholder": .string(placeholder)],
                 actions: ControlActions(fill: { text = $0 }, submit: submit))
    }
}
