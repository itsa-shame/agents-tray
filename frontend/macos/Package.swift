// swift-tools-version: 6.0
// The macOS client of Traika (docs/native-clients/macos.md): AppKit + SwiftUI over the backend's protocol.
// swift build / swift test on a Mac; scripts/build-app.sh puts the app bundle together with the backend and the CLI.

import PackageDescription

let package = Package(
    name: "Traika",
    platforms: [.macOS(.v14)],
    products: [
        .executable(name: "traika", targets: ["traika"])
    ],
    targets: [
        // The protocol (docs/protocol): its models and API, JSON-RPC over the backend's socket.
        .target(name: "TraikaProtocol"),
        // What the windows show, without AppKit: texts, formatting, the card's rows and model, the marks.
        .target(name: "TraikaPresentation", dependencies: ["TraikaProtocol"]),
        // The menu-bar app: AppKit and SwiftUI. A debug build carries the end-to-end harness's test engine
        // (TestEngine/, started with --ui-test-control); a release build has none.
        .target(name: "TraikaApp", dependencies: ["TraikaProtocol", "TraikaPresentation"],
                swiftSettings: [.define("TRAIKA_TEST_ENGINE", .when(configuration: .debug))]),
        .executableTarget(name: "traika", dependencies: ["TraikaApp"]),
        .testTarget(name: "TraikaProtocolTests", dependencies: ["TraikaProtocol"]),
        .testTarget(name: "TraikaPresentationTests", dependencies: ["TraikaPresentation"])
    ]
)
