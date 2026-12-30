import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// Folder mappings (docs/remote-agents/ui.md): a launch on a server in a folder without a copy there asks the review
/// first (its window), maps the folder with the answers, then launches again; Settings › Machines maps a picked folder
/// the same way, ends a mapping (keeping or deleting the copy), saves its own patterns, resolves a conflict, syncs now.
/// Failures are told in an alert, a pattern the backend refuses on the page (the Windows client's
/// AgentActions.Folders).
extension AppActions: FoldersActions {
    func mapFolder(machineId: String) async {
        guard let folder = await Dialogs.shared.pickFolder(title: texts.chooseFolder) else { return }
        do {
            guard case .review(let review) = try await backend.api.folders.map(machineId: machineId, folder: folder)
            else { return }
            guard let answers = await reviewFolder?(review.folder, false) else { return }
            let mapped = try await backend.api.folders.map(machineId: machineId, folder: folder, answers: answers)
            if case .refused(let refused) = mapped {
                await Dialogs.shared.alert(texts.actionError, texts.refusalText(refused.reason, detail: refused.detail))
            }
        } catch {
            ClientLog.shared.error("folders: could not map \(folder) to \(machineId): \(error.localizedDescription)")
            await Dialogs.shared.alert(texts.actionError, error.localizedDescription)
        }
    }

    func unmap(_ folder: FolderState) async {
        let texts = texts
        let machine = machines?().first { $0.id == folder.machineId }?.name ?? folder.machineId
        let title = Texts.format(texts.unmapTitle, folderName(of: folder.localFolder))
        // Keep first (the default button), Delete drawn as destroying, then Cancel: the order the other clients ask in.
        let choice = await Dialogs.shared.choose(title, Texts.format(texts.unmapText, machine),
                                                 buttons: [texts.unmapKeepCopy, texts.unmapDeleteCopy],
                                                 cancel: texts.cancel, destructive: texts.unmapDeleteCopy)
        guard let choice else { return }
        let delete = choice == texts.unmapDeleteCopy
        await folderCall(folder) {
            try await self.backend.api.folders.unmap(machineId: folder.machineId, folder: folder.localFolder,
                                                     deleteCopy: delete)
        }
    }

    func setIgnores(_ folder: FolderState, _ ignores: [String]) async -> String? {
        do {
            _ = try await backend.api.folders.setIgnores(machineId: folder.machineId, folder: folder.localFolder,
                                                         ignores: ignores)
            return nil
        } catch let error as BackendError where error.code == .invalidArgument {
            return Texts.format(texts.ignoreInvalid, error.message)
        } catch {
            ClientLog.shared.error("folders: the patterns of \(folder.localFolder) not saved: \(error.localizedDescription)")
            return "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    func resolve(_ folder: FolderState, _ resolution: FolderResolution) async {
        await folderCall(folder) {
            _ = try await self.backend.api.folders.resolve(machineId: folder.machineId, folder: folder.localFolder,
                                                           resolution: resolution)
        }
    }

    func mutagen() async throws -> MutagenInfo {
        try await backend.api.folders.mutagen()
    }

    func exchange(_ folder: FolderState) async {
        await folderCall(folder) {
            _ = try await self.backend.api.folders.exchange(machineId: folder.machineId, folder: folder.localFolder)
        }
    }

    /// `launch.launch`, its folder mapped first where it has no copy (`launchMappingTheFolder`); a server the user was not
    /// asked about yet (`accessNotGiven`) is asked about, then launched on once more with the answer. Nil when one of the
    /// two was cancelled.
    func launchAskingFirst(_ request: LaunchRequest) async throws -> LaunchOutcome? {
        let outcome = try await launchMappingTheFolder(request)
        guard case .accessNotGiven(let missing) = outcome else { return outcome }

        guard let answer = await askAccess?(missing.offer), !isCancelled(request) else {
            ClientLog.shared.information("launch: the question for \(missing.offer.machineId) was cancelled")
            return nil
        }
        return try await backend.api.launch.launch(request: request.with(access: answer))
    }

    /// `launch.launch`; a folder without a copy on the server (`folderNotMapped`) is reviewed first (the review
    /// window), mapped with the answers, then launched again once (that call waits for the first pass). Nil when the
    /// review was cancelled: nothing starts, nothing to tell.
    func launchMappingTheFolder(_ request: LaunchRequest) async throws -> LaunchOutcome? {
        let first = try await backend.api.launch.launch(request: request)
        guard let review = ServerLaunch.review(in: first) else { return first }

        ClientLog.shared.information("launch: \(review.localFolder) has no copy on \(review.machineId): its review")
        guard let answers = await reviewFolder?(review, true), !isCancelled(request) else {
            ClientLog.shared.information("launch: the review of \(review.localFolder) was cancelled")
            return nil
        }
        let mapped = try await backend.api.folders.map(machineId: review.machineId, folder: review.localFolder,
                                                       answers: answers)
        if case .refused(let refused) = mapped {
            let reason = texts.refusalText(refused.reason, detail: refused.detail)
            return .failed(LaunchOutcome.Failed(error: Texts.format(texts.folderMapRefused, reason)))
        }
        if isCancelled(request) {
            // Cancelled while the mapping was made: its first copy has just begun and goes with it (what was copied
            // stays on the server).
            try await backend.api.folders.unmap(machineId: review.machineId, folder: review.localFolder, deleteCopy: false)
            return nil
        }
        switch ServerLaunch.afterMap(mapped, review: review, texts: texts) {
        case .launchAgain:
            ClientLog.shared.information("launch: \(review.localFolder) mapped on \(review.machineId): launching again")
            let again = try await backend.api.launch.launch(request: request)
            return ServerLaunch.review(in: again) == nil
                ? again : .failed(LaunchOutcome.Failed(error: Texts.format(texts.folderMapRefused, review.localFolder)))
        case .tell(let outcome):
            return outcome
        }
    }

    private func folderCall(_ folder: FolderState, _ call: @escaping @MainActor () async throws -> Void) async {
        do {
            try await call()
        } catch {
            ClientLog.shared.error("folders: a call about \(folder.localFolder) on \(folder.machineId) failed: "
                + error.localizedDescription)
            await Dialogs.shared.alert(texts.actionError, error.localizedDescription)
        }
    }
}
