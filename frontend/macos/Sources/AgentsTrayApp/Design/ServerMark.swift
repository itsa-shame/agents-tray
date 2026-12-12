import SwiftUI

/// A server's mark (U14, U15): the system's rack symbol, on a server's tile and before a server's session; its tip names
/// the machine.
struct ServerMark: View {
    let size: CGFloat
    let help: String

    var body: some View {
        Image(systemName: "server.rack")
            .font(.system(size: size))
            .foregroundStyle(.secondary)
            .help(help)
    }
}

extension CardStyle {
    /// A tile whose machine cannot be reached is drawn faint (U14).
    static let unavailableOpacity = 0.45
}
