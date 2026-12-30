import { OpenParams } from './ide/params';
import { LaunchRegistry } from './registry';
import { Disposable } from './types';

/**
 * The terminal `ide.open` opens: titled `title`, in `folder`, running `command` directly (no shell). Transient, so VS
 * Code never persists it and never revives its process when the window reloads or the app restarts: a revived
 * `agents-toolkit-cli run --launch <id>` would start the agent again.
 */
export interface TerminalSpec {
  readonly name: string;
  readonly shellPath: string;
  readonly shellArgs: readonly string[];
  readonly cwd: string;
  readonly isTransient: true;
}

/** What the extension does with a terminal it opened. */
export interface TerminalHandle {
  /** Selects the tab and shows the terminal; with `preserveFocus` false it also takes the keyboard focus. */
  show(preserveFocus: boolean): void;
  /** Closes the tab, which ends its process. */
  dispose(): void;
}

/** The window's terminals and the events the extension follows (VS Code's API in the extension, a fake in tests). */
export interface TerminalHost<T extends TerminalHandle> {
  create(spec: TerminalSpec): T;
  /** Closes this window; settles when the command returns. */
  closeWindow(): PromiseLike<unknown>;
  /** Whether the terminal's tab is still open. */
  isOpen(terminal: T): boolean;
  /** Settles once the terminal's process runs (after the folder was trusted, on a first open). */
  processStarted(terminal: T): PromiseLike<unknown>;
  onWindowFocused(listener: () => void): Disposable;
  onTrustGranted(listener: () => void): Disposable;
  onActiveTerminalChanged(listener: (terminal: T | undefined) => void): Disposable;
  /** The user typed into a terminal (or otherwise used it). */
  onTerminalInteracted(listener: (terminal: T) => void): Disposable;
  onTerminalClosed(listener: (terminal: T) => void): Disposable;
}

/** Shows a new terminal now and again while the window settles. */
export interface TerminalRevealer<T> {
  reveal(terminal: T): void;
}

/** The terminal options of an `ide.open`. */
export function terminalSpec(open: OpenParams): TerminalSpec {
  const [shellPath, ...shellArgs] = open.command;
  return { name: open.title, shellPath, shellArgs, cwd: open.folder, isTransient: true };
}

/** Opens the terminal of an `ide.open`, remembers it under the launch's id, and shows it. */
export function createTerminalStarter<T extends TerminalHandle>(
  host: TerminalHost<T>,
  registry: LaunchRegistry<T>,
  revealer: TerminalRevealer<T>,
): (open: OpenParams) => T {
  return (open) => {
    const terminal = host.create(terminalSpec(open));
    registry.add(open.launch, terminal);
    revealer.reveal(terminal);
    return terminal;
  };
}
