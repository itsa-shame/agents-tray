import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Remote agents' kinds each have their own words in both languages: the backend sends kinds, never prose (the Windows
/// client's RemoteTextsTests).
struct MachineTextsTests {
    private static let languages: [Texts] = [.english, .russian]

    @Test(arguments: languages)
    func everySetupFailureHasItsOwnTextWithWhatToDo(texts: Texts) {
        let words = SetupFailureReason.allCases.map(texts.failureText)

        #expect(words.allSatisfy { !$0.trimmingCharacters(in: .whitespaces).isEmpty && !$0.hasPrefix("Fail") })
        #expect(Set(words).count == words.count)
        #expect(words.count == 30)
    }

    @Test(arguments: languages)
    func everyConnectionProblemAndStateIsWorded(texts: Texts) {
        let problems = ServerProblem.allCases.filter { $0 != .otherProtocol }.map { texts.problemText($0, build: "0.9.0+old") }

        #expect(Set(problems).count == problems.count)
        #expect(texts.problemText(.otherBuild, build: "x") == texts.problemText(.otherProtocol, build: "x"))
        let states = MachineConnectionState.allCases.map { texts.connectionState($0) } + [texts.connectionState(nil)]
        #expect(Set(states).count == 5)
    }

    @Test(arguments: languages)
    func everyFolderProblemConflictAndRefusalIsWorded(texts: Texts) {
        let problems = FolderProblemKind.allCases.map {
            texts.folderProblemText(FolderProblem(kind: $0, detail: "", path: "a.txt", ref: "refs/heads/main"))
        }
        let conflicts = FolderConflictKind.allCases.map(texts.conflictText)
        let refusals = FolderRefusal.allCases.map { texts.refusalText($0, detail: "detail") }

        #expect(Set(problems).count == problems.count)
        #expect(Set(conflicts).count == conflicts.count)
        #expect(Set(refusals).count == refusals.count)
        #expect(problems.contains { $0.contains("a.txt") })
    }

    @Test(arguments: languages)
    func everyStepAndExistingInstallKindIsNamed(texts: Texts) {
        let steps = SetupStep.allCases.map { texts.stepName($0, agent: .codex) }
        let kinds = ExistingInstallKind.allCases.map {
            texts.existingText(ExistingInstall(kind: $0, build: "0.9.0"), thisBuild: "0.10.0")
        }

        #expect(Set(steps).count == steps.count)
        #expect(Set(kinds).count == kinds.count)
        #expect(steps.contains { $0.contains("Codex") })
    }

    @Test func theConflictCountFollowsEachLanguagesPlurals() {
        #expect(Texts.english.conflictCount(1) == "1 conflict")
        #expect(Texts.english.conflictCount(2) == "2 conflicts")
        #expect(Texts.russian.conflictCount(1) == "1 конфликт")
        #expect(Texts.russian.conflictCount(3) == "3 конфликта")
        #expect(Texts.russian.conflictCount(5) == "5 конфликтов")
    }

    @Test(arguments: [(950, Language.en, "950 B"), (1_500, .en, "1.5 KB"), (12_400_000, .en, "12.4 MB"),
                      (250_000_000, .en, "250 MB"), (1_230_000_000, .ru, "1,2 ГБ")])
    func aSizeReadsInDecimalUnits(bytes: Int, language: Language, text: String) {
        #expect(Formatting.size(bytes, Texts.for(language)) == text)
    }

    @Test func aRefReadsAsPeopleNameIt() {
        #expect(Texts.refName("refs/heads/main") == "main")
        #expect(Texts.refName("refs/tags/v1.0") == "v1.0")
        #expect(Texts.refName("HEAD") == "HEAD")
        #expect(Texts.refName(nil) == "?")
    }

    @Test func everyRemoteTextIsInBothLanguagesWithTheSamePlaceholders() {
        #expect(remoteEnglishTexts.count == remoteRussianTexts.count)
        for (key, english) in remoteEnglishTexts {
            let russian = remoteRussianTexts[key]
            #expect(russian != nil, "\(key) has no Russian text")
            #expect(Self.placeholders(english) == Self.placeholders(russian ?? ""), "\(key) differs in its placeholders")
        }
    }

    @Test func theSettingsSearchFindsTheMachinesPageInBothLanguages() {
        let nodes = SettingsTree.nodes(shortcuts: false)
        let index = SettingsSearch.index(nodes, subscriptions: [])

        #expect(SettingsSearch.match(nodes, index, query: "ssh").hits.contains(.machines))
        #expect(SettingsSearch.match(nodes, index, query: "сервер").hits.contains(.machines))
        #expect(SettingsTree.path(nodes, .machines) == [.machines])
        // The pages under Machines: their own words find them, a hit on Machines does not bring them.
        #expect(SettingsTree.path(nodes, .folderSync) == [.machines, .folderSync])
        #expect(SettingsSearch.match(nodes, index, query: "debian").hits == [.machines])
        #expect(SettingsSearch.match(nodes, index, query: "mutagen").hits == [.mutagen])
        // Folder sync and the shared toolkit both have conflicts of their own.
        #expect(SettingsSearch.match(nodes, index, query: "конфликты").hits == [.toolkit, .folderSync])
        #expect(SettingsSearch.match(nodes, index, query: "конфликты").pages == [.agents, .toolkit, .machines, .folderSync])
        // Machines comes after the Agents section, whose last page is Shared toolkit.
        #expect(nodes.map(\.page).firstIndex(of: .machines) == nodes.map(\.page).firstIndex(of: .toolkit).map { $0 + 1 })
        #expect(SettingsTree.path(nodes, .memory) == [.agents, .memory])
        #expect(SettingsSearch.match(nodes, index, query: "ai-memory").hits.contains(.memory))
        #expect(SettingsSearch.match(nodes, index, query: "общая память").hits.contains(.memory))
    }

    private static func placeholders(_ text: String) -> Set<String> {
        Set((0..<4).map { "{\($0)}" }.filter(text.contains))
    }
}
