import AppKit

/// A token put on the clipboard, marked as password managers mark theirs (nspasteboard.org), so clipboard managers leave
/// it out of their history, and kept on this Mac (no Universal Clipboard).
@MainActor
enum SecretPasteboard {
    private static let concealed = NSPasteboard.PasteboardType("org.nspasteboard.ConcealedType")

    static func copy(_ text: String) -> Bool {
        let board = NSPasteboard.general
        board.prepareForNewContents(with: .currentHostOnly)
        board.setString("", forType: concealed)
        return board.setString(text, forType: .string)
    }
}
