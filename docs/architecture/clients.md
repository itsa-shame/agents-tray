# Platform shells

What each client does its own way per desktop. Windows: `IPlatformShell` (`WindowsShell`) with `CardWindow` and
`PanelWindow`; macOS: the Swift client's `AgentsToolkitApp`; Linux: `LinuxShell` (`ui/shell.py`) under its own
`TrayController`, with the same members in Python's spelling. The look they share: [design.md](../design.md).

| | Windows | macOS | Linux |
|---|---|---|---|
| Tray | `Shell_NotifyIcon` v4 on a hidden Win32 window | `NSStatusItem` with a template image (`TrayIcon`) | StatusNotifierItem + DBusMenu over Gio.DBus (`tray/`); registers again when the watcher appears; no session bus: no icon |
| Tray menu | `TrackPopupMenuEx`, dark through uxtheme | `NSMenu` under the status item | DBusMenu drawn by the panel; starts with "Open card", since GNOME's extension opens the menu on a click |
| Card | a WinUI window without title bar, always on top, out of the switchers, acrylic that stays active without the focus; hidden, never closed | a borderless, non-activating `NSPanel` (`CardPanel`), `Stationary`; hides on Esc, a second click or losing key | an undecorated `Adw.Window` (`ui/card_window.py`), sized to its content; hides when it loses the focus (not while a dialog is up) and on Esc |
| History, settings | `PanelWindow`s centred on the tray's monitor, Mica, no minimize or maximize; Esc closes | titled `NSWindow`s, 720×600 / 1040×700; Esc and Cmd+W close | `Adw.Window`s with a header bar, 720×600 / 1040×700; Esc backs out of a menu or editor first, then closes |
| Settings sheets ([PLAN](../settings-sheets/PLAN.md)) | an overlay in the settings view: a scrim and a card (`SheetFrame`) | an AppKit sheet of the settings window (`SettingsSheetPresenter`, `beginSheet` / `endSheet`) with a SwiftUI `SheetFrame` | an `Adw.Dialog` over the settings window |
| Card menus | WinUI `MenuFlyout` from the shared menu model | SwiftUI `Menu` / `NSMenu` from the same model | the app's own overlay (`ui/menu_layer.py`; see [decisions](../decisions.md)) |
| Dialogs | `ContentDialog` over the card or the active settings window | the system's alerts and open panel | `Adw.AlertDialog` inside the card or the active settings window; `Gtk.FileDialog` for folders |
| Place | the work-area corner next to the tray | centred under the status item, inside the visible frame, refitted after every scan | X11 (GNOME runs on XWayland): under the clicked icon, set before the map and once more when managed (`platform/x11.py`); Wayland: the compositor |
| Direction | downward when the taskbar is at the top, else upward | always downward | X11: from the clicked icon's half of the screen; otherwise downward |
| Shortcuts | `RegisterHotKey`, recorded with a low-level keyboard hook | none | none: bind `agents-toolkit --show` in the compositor |
| Theme | registry (light/dark, transparency, accent) | the system's appearance, live | `Adw.StyleManager`, live; GNOME's top bar is always dark |
| Focus a session | the runner selects its tab and names the window; without a runner, AttachConsole and UI Automation find the Windows Terminal tab | AppleScript over Terminal and iTerm2 tabs by tty (`SessionFocus`) | Hyprland: `hyprctl` by the pid's ancestors (`platform/focus.py`) |
| Permissions | none | TCC Automation for Terminal and iTerm2, asked at first use or by the source installer | none |
