import AgentsToolkitPresentation
import AppKit

/// Shows the menu-bar icon and plays its motion (`TrayLook`): a timer runs only while the icon moves, and a tick that
/// changes nothing redraws nothing. With "Reduce motion" on the icon stands still.
@MainActor
final class TrayIconPlayer {
    private weak var button: NSStatusBarButton?
    private let lamp = TrayLampView(frame: NSRect(x: 0, y: 0, width: TrayIcon.size, height: TrayIcon.size))
    private var facts = TrayLook(sessions: 0)
    private var tick = 0
    private var timer: Timer?
    private var motionObserver: (any NSObjectProtocol)?

    /// The icon in the menu bar now.
    private(set) var shown: TrayLook?

    /// Puts the icon and its lamp on the status item's button.
    func attach(to button: NSStatusBarButton) {
        self.button = button
        button.addSubview(lamp)
        motionObserver = NSWorkspace.shared.notificationCenter.addObserver(
            forName: NSWorkspace.accessibilityDisplayOptionsDidChangeNotification, object: nil, queue: .main) { [weak self] _ in
                MainActor.assumeIsolated { self?.play() }
            }
        play()
    }

    /// - Parameter look: the counts; the face and the lamp are the player's.
    func show(_ look: TrayLook) {
        guard look != facts else { return }
        facts = look
        play()
    }

    func stop() {
        timer?.invalidate()
        timer = nil
        if let motionObserver { NSWorkspace.shared.notificationCenter.removeObserver(motionObserver) }
        motionObserver = nil
    }

    private func play() {
        let moves = facts.moves && !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion
        if moves, timer == nil {
            tick = 0
            let timer = Timer(timeInterval: TrayLook.tick, repeats: true) { [weak self] _ in
                MainActor.assumeIsolated { self?.next() }
            }
            timer.tolerance = TrayLook.tick / 5
            // Also while a menu is open.
            RunLoop.main.add(timer, forMode: .common)
            self.timer = timer
        } else if !moves {
            timer?.invalidate()
            timer = nil
        }
        draw()
    }

    private func next() {
        tick += 1
        draw()
    }

    private func draw() {
        let look = timer == nil ? facts.still : facts.at(tick)
        guard look != shown, let button else { return }
        button.image = TrayIcon.image(look)
        lamp.look = look
        lamp.isHidden = look.lamp <= 0
        // The image sits in the button's middle, wherever the bar's height puts it.
        lamp.setFrameOrigin(NSPoint(x: (button.bounds.width - TrayIcon.size) / 2, y: (button.bounds.height - TrayIcon.size) / 2))
        shown = look
    }
}
