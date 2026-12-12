import AppKit
import Observation
import SwiftUI

/// The one place the setup login's password lives (decision 10, U6): an AppKit secure field, never bound to model state.
/// The Add machine model reads it when it makes the probe's login and clears it after the probe and when the window
/// closes (`AddMachineModel.attachPassword`). The holder keeps the field itself, so what was typed survives the server
/// step leaving the window (the probe comes two steps later); it goes with the window. Only whether it is empty is
/// observed (the test engine reports that, never the text).
@MainActor
@Observable
final class PasswordHolder {
    private(set) var isEmpty = true
    @ObservationIgnored let field = NSSecureTextField()

    /// What is typed now.
    var value: String { field.stringValue }

    func clear() {
        field.stringValue = ""
        changed()
    }

    /// The test engine's `fill`: typed into the field itself, as a person would.
    func fill(_ text: String) {
        field.stringValue = text
        changed()
    }

    /// The field's text changed (typed, filled or cleared).
    func changed() {
        let empty = field.stringValue.isEmpty
        if empty != isEmpty { isEmpty = empty }
    }
}

/// The secure field in the form: dots only, no reveal button (macOS's own NSSecureTextField, the holder's).
struct PasswordBox: NSViewRepresentable {
    let holder: PasswordHolder
    let placeholder: String

    func makeCoordinator() -> Coordinator {
        Coordinator(holder: holder)
    }

    func makeNSView(context: Context) -> NSSecureTextField {
        let field = holder.field
        field.placeholderString = placeholder
        field.bezelStyle = .roundedBezel
        field.delegate = context.coordinator
        return field
    }

    func updateNSView(_ field: NSSecureTextField, context: Context) {
        field.placeholderString = placeholder
    }

    /// Tells the holder when a person types, so whether the field is empty stays current.
    @MainActor
    final class Coordinator: NSObject, NSTextFieldDelegate {
        private let holder: PasswordHolder

        init(holder: PasswordHolder) {
            self.holder = holder
        }

        func controlTextDidChange(_ notification: Notification) {
            holder.changed()
        }
    }
}
