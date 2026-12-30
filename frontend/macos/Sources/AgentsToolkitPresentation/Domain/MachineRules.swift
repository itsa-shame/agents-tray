import AgentsToolkitProtocol
import Foundation

/// The checks the C# Domain makes on a server's values (Machine.CheckedName, SshEndpoint.IsAddress / IsPort / IsUser),
/// so a form refuses what the backend would refuse before it is asked. The same rules in the three clients.
extension Machine {
    /// Longest name a server may have in the tray.
    public static let maxNameLength = 40

    /// A server's name as it is stored: trimmed, 1 to `maxNameLength` long, one line; nil for a name that is not.
    public static func checkedName(_ name: String?) -> String? {
        guard let trimmed = name?.trimmingCharacters(in: .whitespacesAndNewlines), !trimmed.isEmpty,
              trimmed.utf16.count <= maxNameLength, !TextChecks.hasControl(trimmed)
        else { return nil }
        return trimmed
    }
}

extension SshEndpoint {
    public static let defaultPort = 22
    public static let maxAddressLength = 253
    private static let maxPort = 65535
    private static let addressCharacters = CharacterSet(charactersIn:
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789._:%[]-")
    private static let userFirst = CharacterSet(charactersIn: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_")
    private static let userRest = CharacterSet(charactersIn:
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789._-")

    /// A host name, an IPv4 address or an IPv6 one (with a zone): letters, digits and `. - _ : % [ ]`, not starting with
    /// `-` (ssh would read it as an option).
    public static func isAddress(_ address: String?) -> Bool {
        guard let address, !address.isEmpty, address.utf16.count <= maxAddressLength, !address.hasPrefix("-") else {
            return false
        }
        return address.unicodeScalars.allSatisfy(addressCharacters.contains)
    }

    public static func isPort(_ port: Int) -> Bool {
        (1...maxPort).contains(port)
    }

    /// A login name as Debian and Ubuntu allow it: a letter or an underscore first, at most 32.
    public static func isUser(_ user: String?) -> Bool {
        guard let user, let first = user.unicodeScalars.first, user.unicodeScalars.count <= 32 else { return false }
        return userFirst.contains(first) && user.unicodeScalars.dropFirst().allSatisfy(userRest.contains)
    }
}

/// Checks over text the C# Domain makes with `char.IsControl`.
enum TextChecks {
    static func hasControl(_ text: String) -> Bool {
        text.unicodeScalars.contains { $0.properties.generalCategory == .control }
    }
}
