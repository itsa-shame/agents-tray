@testable import AgentsToolkitPresentation
import Testing

/// A run's output coloured line by line (WinUI.Tests/Components/Machines/OutputColorizerTests.cs).
struct OutputColorizerTests {
    private func kinds(_ lines: String...) -> [OutputKind] {
        var colorizer = OutputColorizer()
        return lines.map { line in colorizer.next(line).first { $0.kind != .link }!.kind }
    }

    @Test func aptErrorsCarryTheIndentedLinesUnderThemUntilTheNextLineOfItsOwn() {
        let kinds = kinds(
            "Err:5 http://archive.example/ubuntu noble/universe amd64 Packages",
            "  Hash Sum mismatch",
            "   - SHA256:ce57756edcce0a5f7993ceb89057e1510148e04e3b85a066d780e4bc00485c8a",
            "Get:7 http://archive.example/ubuntu noble-security/multiverse amd64 Packages [68.4 kB]",
            "E: Unable to fetch some archives, maybe run apt-get update or try with --fix-missing?",
            "The following NEW packages will be installed:",
            "  tmux git")

        #expect(kinds == [.error, .error, .error, .quiet, .error, .plain, .plain])
    }

    @Test(arguments: [
        ("W: Some index files failed to download.", OutputKind.warning),
        ("apt-get failed (attempt 1); fetching the lists again", .warning),
        ("warning: setlocale: LC_ALL: cannot change locale", .warning),
        ("error: could not lock config file", .error),
        ("curl: (6) Could not resolve host: example.invalid", .error),
        ("installed: tmux git bubblewrap ca-certificates curl", .success),
        ("done.", .success),
        ("✔ Claude Code successfully installed!", .success),
        ("Setting up tmux (3.4-1ubuntu0.1) ...", .quiet),
        ("Reading package lists...", .quiet),
        ("installing: tmux git", .plain),
        ("", .plain),
    ])
    func aLineIsColouredByWhatItSays(line: String, kind: OutputKind) {
        #expect(OutputColorizer.kind(of: line) == kind)
    }

    @Test func addressesAreLinksInsideTheLineButNotInFaintProgress() {
        var colorizer = OutputColorizer()

        let failed = colorizer.next("E: Failed to fetch http://archive.example/pool/perl.deb  Hash Sum mismatch")
        let fetched = colorizer.next("Get:1 http://archive.example/ubuntu noble InRelease [256 kB]")

        #expect(failed == [OutputSpan("E: Failed to fetch ", .error),
                           OutputSpan("http://archive.example/pool/perl.deb", .link),
                           OutputSpan("  Hash Sum mismatch", .error)])
        #expect(fetched == [OutputSpan("Get:1 http://archive.example/ubuntu noble InRelease [256 kB]", .quiet)])
    }

    @Test func resetForgetsTheErrorAbove() {
        var colorizer = OutputColorizer()
        _ = colorizer.next("E: Unable to fetch some archives")

        colorizer.reset()

        #expect(colorizer.next("  tmux") == [OutputSpan("  tmux", .plain)])
    }
}
