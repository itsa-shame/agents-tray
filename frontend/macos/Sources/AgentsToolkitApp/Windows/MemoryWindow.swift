import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// The memory browser in a window of its own (`memory-browser`; docs/memory-browser/PLAN.md), opened from Settings ›
/// Agents › Memory: one at a time, beside the settings, which may be closed meanwhile. The pages are read when it opens
/// and again whenever it gets the focus.
@MainActor
final class MemoryWindow {
    private let backend: RemoteBackend
    private let actions: AppActions
    private(set) var window: PanelWindow?
    private var model: MemoryBrowserModel?

    init(backend: RemoteBackend, actions: AppActions) {
        self.backend = backend
        self.actions = actions
    }

    private var texts: Texts { Texts.for(backend.state.config.language) }

    func show() {
        if let window { return window.present() }
        let model = MemoryBrowserModel(actions: actions, texts: texts)
        let instance = UUID().uuidString
        let window = PanelWindow(name: "memory-browser", instance: instance, title: texts.memoryBrowserTitle,
                                 size: MemoryBrowserView.size, content: MemoryBrowserView(instance: instance, model: model))
        // Esc leaves the edit first, then the window; neither it nor the close button drops an edit unasked.
        window.keysMayClose = { [weak self] in
            guard model.open.isEditing else { return true }
            Task { await self?.leaveEdit(model) }
            return false
        }
        window.mayClose = { [weak self] in
            guard model.open.hasChanges else { return true }
            Task { await self?.closeAsked(model) }
            return false
        }
        window.onFocus = { Task { await model.read() } }
        window.onClose = { [weak self] in
            self?.window = nil
            self?.model = nil
        }
        self.window = window
        self.model = model
        window.present()
        Task { await model.read() }
    }

    /// The language or a subscription's name changed: the open browser words its pages anew.
    func retext() {
        model?.showTexts(texts)
        window?.title = texts.memoryBrowserTitle
    }

    private func leaveEdit(_ model: MemoryBrowserModel) async {
        if await model.mayLeave() { model.open.endEdit() }
    }

    private func closeAsked(_ model: MemoryBrowserModel) async {
        guard await model.mayLeave() else { return }
        model.open.endEdit()
        window?.close()
    }
}
