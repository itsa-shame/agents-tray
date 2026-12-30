// swift-tools-version: 6.0
// The macOS client of Agents Toolkit (docs/native-clients/macos.md): AppKit + SwiftUI over the backend's protocol.
// swift build / swift test on a Mac; scripts/build-app.sh puts the app bundle together with the backend and the CLI.

import PackageDescription

let package = Package(
    name: "AgentsToolkit",
    platforms: [.macOS(.v14)],
    products: [
        .executable(name: "agents-toolkit", targets: ["agents-toolkit"])
    ],
    targets: [
        // The protocol (docs/protocol): its models and API, JSON-RPC over the backend's socket.
        .target(name: "AgentsToolkitProtocol"),
        // What the windows show, without AppKit: texts, formatting, the card's rows and model, the marks.
        .target(name: "AgentsToolkitPresentation", dependencies: ["AgentsToolkitProtocol"]),
        // The menu-bar app: AppKit and SwiftUI. A debug build carries the end-to-end harness's test engine
        // (TestEngine/, started with --ui-test-control); a release build has none.
        .target(name: "AgentsToolkitApp", dependencies: ["AgentsToolkitProtocol", "AgentsToolkitPresentation"],
                swiftSettings: [.define("AGENTS_TOOLKIT_TEST_ENGINE", .when(configuration: .debug))]),
        .executableTarget(name: "agents-toolkit", dependencies: ["AgentsToolkitApp"]),
        .testTarget(name: "AgentsToolkitProtocolTests", dependencies: ["AgentsToolkitProtocol"]),
        .testTarget(name: "AgentsToolkitPresentationTests", dependencies: ["AgentsToolkitPresentation"])
    ]
)
