// In-memory stand-ins for the clock, the terminals and the log, so the logic runs without VS Code.
import { OpenParams, parseOpenParams } from '../../src/core/ide/params';
import { TerminalHandle, TerminalHost, TerminalSpec } from '../../src/core/terminal';
import { Clock, Disposable, Logger } from '../../src/core/types';

export const NOW = Date.parse('2026-11-17T09:23:20.000Z');
export const ID = '0123456789abcdef0123456789abcdef';
export const OTHER_ID = 'fedcba9876543210fedcba9876543210';
export const FOLDER = '/home/user/Projects/site';
export const CLI = '/opt/agents-toolkit/agents-toolkit-cli';

/** `ide.open`'s parameters, valid unless overridden; `undefined` drops a field. */
export function openFields(overrides: Record<string, unknown> = {}): Record<string, unknown> {
  const launch = typeof overrides.launch === 'string' ? overrides.launch : ID;
  const base: Record<string, unknown> = {
    launch,
    folder: FOLDER,
    title: 'Claude',
    command: [CLI, 'run', '--cwd', FOLDER, '--launch', launch, '--account', 'work'],
  };
  const merged = { ...base, ...overrides };
  return Object.fromEntries(Object.entries(merged).filter(([, value]) => value !== undefined));
}

/** `ide.open`'s parameters, checked (they must be valid). */
export function openParams(overrides: Record<string, unknown> = {}): OpenParams {
  const parsed = parseOpenParams(openFields(overrides));
  if (!parsed.ok) throw new Error(parsed.reason);
  return parsed.value;
}

interface Timer {
  readonly id: number;
  readonly due: number;
  readonly callback: () => void;
  readonly interval: number | undefined;
}

/** Time that moves only when told to; timers run in order as it passes them. */
export class FakeClock implements Clock {
  private time: number;
  private timers: readonly Timer[] = [];
  private nextId = 1;

  constructor(start: number = NOW) {
    this.time = start;
  }

  now(): number {
    return this.time;
  }

  setTimeout(callback: () => void, ms: number): Disposable {
    return this.schedule(callback, ms, undefined);
  }

  setInterval(callback: () => void, ms: number): Disposable {
    return this.schedule(callback, ms, ms);
  }

  get pending(): number {
    return this.timers.length;
  }

  advance(ms: number): void {
    const target = this.time + ms;
    for (;;) {
      const next = [...this.timers].sort((a, b) => a.due - b.due || a.id - b.id)[0];
      if (next === undefined || next.due > target) break;
      this.time = next.due;
      this.timers = this.timers.filter((timer) => timer.id !== next.id);
      if (next.interval !== undefined) this.timers = [...this.timers, { ...next, due: next.due + next.interval }];
      next.callback();
    }
    this.time = target;
  }

  private schedule(callback: () => void, ms: number, interval: number | undefined): Disposable {
    const id = this.nextId++;
    this.timers = [...this.timers, { id, due: this.time + ms, callback, interval }];
    return { dispose: () => (this.timers = this.timers.filter((timer) => timer.id !== id)) };
  }
}


/** A typed event: listeners in, `fire` out. */
export class Emitter<T> {
  private listeners: readonly ((value: T) => void)[] = [];

  readonly event = (listener: (value: T) => void): Disposable => {
    this.listeners = [...this.listeners, listener];
    return { dispose: () => (this.listeners = this.listeners.filter((known) => known !== listener)) };
  };

  fire(value: T): void {
    [...this.listeners].forEach((listener) => listener(value));
  }

  get count(): number {
    return this.listeners.length;
  }
}

/** What happened, in order, across terminals and the window: "dispose:<name>", "closeWindow". */
export class EventLog {
  entries: readonly string[] = [];

  add(entry: string): void {
    this.entries = [...this.entries, entry];
  }
}

export class FakeTerminal implements TerminalHandle {
  shows: readonly boolean[] = [];
  disposed = 0;

  constructor(
    readonly spec: TerminalSpec,
    private readonly log: EventLog = new EventLog(),
  ) {}

  show(preserveFocus: boolean): void {
    this.shows = [...this.shows, preserveFocus];
  }

  dispose(): void {
    this.disposed += 1;
    this.log.add(`dispose:${this.spec.name}`);
  }
}

/** Promise parts a test settles by hand. */
export function deferred<T>(): { promise: Promise<T>; resolve: (value: T) => void; reject: (error: unknown) => void } {
  let resolve: (value: T) => void = () => undefined;
  let reject: (error: unknown) => void = () => undefined;
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

/** A window's terminals and events, driven by the test. */
export class FakeHost implements TerminalHost<FakeTerminal> {
  terminals: readonly FakeTerminal[] = [];
  readonly windowFocused = new Emitter<void>();
  readonly trustGranted = new Emitter<void>();
  readonly activeChanged = new Emitter<FakeTerminal | undefined>();
  readonly interacted = new Emitter<FakeTerminal>();
  readonly closed = new Emitter<FakeTerminal>();
  readonly started = new Map<FakeTerminal, ReturnType<typeof deferred<number>>>();
  readonly log = new EventLog();
  /** The close-window command's pending results, one per call; a test settles them. */
  closeCalls: readonly ReturnType<typeof deferred<unknown>>[] = [];
  failCreate: Error | undefined;

  create(spec: TerminalSpec): FakeTerminal {
    if (this.failCreate) throw this.failCreate;
    const terminal = new FakeTerminal(spec, this.log);
    this.terminals = [...this.terminals, terminal];
    this.started.set(terminal, deferred<number>());
    return terminal;
  }

  closeWindow(): PromiseLike<unknown> {
    this.log.add('closeWindow');
    const call = deferred<unknown>();
    this.closeCalls = [...this.closeCalls, call];
    return call.promise;
  }

  close(terminal: FakeTerminal): void {
    this.terminals = this.terminals.filter((known) => known !== terminal);
    this.closed.fire(terminal);
  }

  isOpen(terminal: FakeTerminal): boolean {
    return this.terminals.includes(terminal);
  }

  processStarted(terminal: FakeTerminal): PromiseLike<unknown> {
    return this.started.get(terminal)?.promise ?? Promise.resolve(undefined);
  }

  onWindowFocused(listener: () => void): Disposable {
    return this.windowFocused.event(listener);
  }

  onTrustGranted(listener: () => void): Disposable {
    return this.trustGranted.event(listener);
  }

  onActiveTerminalChanged(listener: (terminal: FakeTerminal | undefined) => void): Disposable {
    return this.activeChanged.event(listener);
  }

  onTerminalInteracted(listener: (terminal: FakeTerminal) => void): Disposable {
    return this.interacted.event(listener);
  }

  onTerminalClosed(listener: (terminal: FakeTerminal) => void): Disposable {
    return this.closed.event(listener);
  }
}

export class FakeLogger implements Logger {
  lines: readonly string[] = [];

  info(message: string): void {
    this.lines = [...this.lines, `info: ${message}`];
  }

  warn(message: string): void {
    this.lines = [...this.lines, `warn: ${message}`];
  }

  error(message: string): void {
    this.lines = [...this.lines, `error: ${message}`];
  }

  count(level: 'info' | 'warn' | 'error'): number {
    return this.lines.filter((line) => line.startsWith(`${level}:`)).length;
  }
}

/** Lets pending promise callbacks run. */
export function flushPromises(): Promise<void> {
  return new Promise((resolve) => setImmediate(resolve));
}
