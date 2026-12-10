/** Something that stops what it started: an event subscription, a timer, a connection. */
export interface Disposable {
  dispose(): void;
}

/** Where the extension writes what it did and what it skipped (its output channel in VS Code). */
export interface Logger {
  info(message: string): void;
  warn(message: string): void;
  error(message: string): void;
}

/** The time and the timers, replaced by a fake one in tests. */
export interface Clock {
  now(): number;
  setTimeout(callback: () => void, ms: number): Disposable;
  setInterval(callback: () => void, ms: number): Disposable;
}

/** The result of reading a file the tray wrote: the value, or why it cannot be used. */
export type ParseResult<T> =
  | { readonly ok: true; readonly value: T }
  | { readonly ok: false; readonly reason: string };
