import { describeError } from './errors';
import { TerminalHandle, TerminalHost, TerminalRevealer } from './terminal';
import { Clock, Disposable, Logger } from './types';

/** When a new terminal is shown again: after each delay, and until the window closes (both from its creation). */
export interface RevealOptions {
  readonly retryDelaysMs: readonly number[];
  readonly windowMs: number;
}

export interface Revealer<T> extends TerminalRevealer<T>, Disposable {}

/**
 * Shows a new terminal at once and again while the window settles. On a window's first open VS Code shows its welcome
 * page and asks to trust the folder (the terminal's process waits for that), and a show sent then can end up with the
 * panel closed. So the terminal is shown again after short delays and once each when the window gets focus, the folder
 * gets trusted and the process starts. It stops after the window, when the tab closed, when the user typed into it, or
 * when the user picked another terminal after this one was active: their choice is never overridden.
 */
export function createRevealer<T extends TerminalHandle>(
  host: TerminalHost<T>,
  clock: Clock,
  options: RevealOptions,
  logger: Logger,
): Revealer<T> {
  let sessions: ReadonlySet<Disposable> = new Set();

  const forget = (session: Disposable): void => {
    sessions = new Set([...sessions].filter((known) => known !== session));
  };

  return {
    reveal(terminal: T): void {
      terminal.show(false);
      const session: Disposable = revealSession(terminal, host, clock, options, logger, () => forget(session));
      sessions = new Set([...sessions, session]);
    },
    dispose(): void {
      [...sessions].forEach((session) => session.dispose());
      sessions = new Set();
    },
  };
}

function revealSession<T extends TerminalHandle>(
  terminal: T,
  host: TerminalHost<T>,
  clock: Clock,
  options: RevealOptions,
  logger: Logger,
  onEnd: () => void,
): Disposable {
  let ended = false;
  let wasActive = false;
  let parts: readonly Disposable[] = [];

  const end = (): void => {
    if (ended) return;
    ended = true;
    parts.forEach((part) => part.dispose());
    onEnd();
  };
  const again = (): void => {
    if (ended) return;
    if (!host.isOpen(terminal)) {
      end();
      return;
    }
    terminal.show(false);
  };
  const once = (): (() => void) => {
    let fired = false;
    return () => {
      if (fired) return;
      fired = true;
      again();
    };
  };
  const mine = (handler: () => void) => (other: T | undefined) => {
    if (other === terminal) handler();
  };

  parts = [
    ...options.retryDelaysMs.map((ms) => clock.setTimeout(again, ms)),
    clock.setTimeout(end, options.windowMs),
    host.onWindowFocused(once()),
    host.onTrustGranted(once()),
    host.onActiveTerminalChanged((active) => {
      if (active === terminal) wasActive = true;
      else if (wasActive) end();
    }),
    host.onTerminalInteracted(mine(end)),
    host.onTerminalClosed(mine(end)),
  ];
  if (ended) parts.forEach((part) => part.dispose());

  host.processStarted(terminal).then(once(), (error: unknown) => {
    logger.warn(`The terminal's process did not report its start: ${describeError(error)}`);
  });

  return { dispose: end };
}
