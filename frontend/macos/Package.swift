// swift-tools-version: 6.0
// The macOS client of Agents tray (docs/native-clients/macos.md): AppKit + SwiftUI over the backend's protocol.
// swift build / swift test on a Mac; scripts/build-app.sh puts the app bundle together with the backend and the CLI.

import PackageDescription

let package = Package(
    name: "AgentsTray",
    platforms: [.macOS(.v14)],
    products: [
        .executable(name: "agents-tray", targets: ["agents-tray"])
    ],
    targets: [
        // The protocol: generated models and API (Generated/, from codegen/), JSON-RPC over the backend's socket.
        .target(name: "AgentsTrayProtocol"),
        // What the windows show, without AppKit: texts (generated), formatting, the card's rows and model, the marks.
        .target(name: "AgentsTrayPresentation", dependencies: ["AgentsTrayProtocol"]),
        // The menu-bar app: AppKit and SwiftUI. A debug build carries the end-to-end harness's test engine
        // (TestEngine/, started with --ui-test-control); a release build has none.
        .target(name: "AgentsTrayApp", dependencies: ["AgentsTrayProtocol", "AgentsTrayPresentation"],
                swiftSettings: [.define("AGENTS_TRAY_TEST_ENGINE", .when(configuration: .debug))]),
        .executableTarget(name: "agents-tray", dependencies: ["AgentsTrayApp"]),
        .testTarget(name: "AgentsTrayProtocolTests", dependencies: ["AgentsTrayProtocol"]),
        .testTarget(name: "AgentsTrayPresentationTests", dependencies: ["AgentsTrayPresentation"])
    ]
)
