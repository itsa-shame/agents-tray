import { spawn, type ChildProcess } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { killTree, waitForExit } from '../../helpers/process';
import { eventually } from '../../helpers/wait';
import { EngineClient, type JournalEntry } from '../engine/engine-client';
import { AppWindow, Locator } from '../engine/locator';
import { processEnv } from '../sandbox/environment';
import type { Sandbox } from '../sandbox/sandbox';
import {
  type DialogInfo, ENGINE_PROTOCOL, type HotkeyAction, type MenuItem, type TrayState, type WindowInfo, type WindowName,
} from '../engine/protocol';
import type { ClientTarget, LaunchOptions } from './types';

const ANNOUNCEMENT = 'engine.json';
const EXIT_TIMEOUT_MS = 10_000;
const ANSWER_TIMEOUT_MS = 10_000;
/** The first start after a rebuild can take half a minute on Windows (new files are scanned before they load). */
const START_TIMEOUT_MS = 60_000;

/** Which journal entries to pick: each field given must match. */
export type JournalFilter = Partial<Pick<JournalEntry, 'origin' | 'kind' | 'action' | 'window'>>;

/**
 * A client's test build running in a sandbox, driven through its engine (protocol 1, the same for the three clients
 * today): the tray, shortcuts, dialogs, the folder picker, windows and the journal. Each OS's ClientTarget launches it.
 */
export class TrayClient {
  readonly tray = {
    /** A click on the tray icon (opens the card; an open card hides). */
    activate: (): Promise<void> => this.client.call('tray.activate'),
    /** A right click on the tray icon; the menu the app built. */
    menu: (): Promise<MenuItem[]> => this.client.call('tray.menu'),
    /** Chooses an entry of the last tray menu by its texts, submenus first. */
    invoke: (path: readonly string[]): Promise<void> => this.client.call('tray.invoke', { path }),
    /** What the icon shows now: its badge and tooltip (the engine leaves null values out; they read null here). */
    state: async (): Promise<TrayState> => {
      const state = await this.client.call<Partial<TrayState>>('tray.state');
      return {
        tooltip: null, badge: null, sessions: 0, working: 0, waiting: 0, finished: 0, face: 'mark', lamp: null,
        drawn: false, ...state,
      };
    },
  };

  readonly hotkeys = {
    /** A global shortcut pressed (the engine raises it; a test never takes the desktop's keys). */
    press: (action: HotkeyAction): Promise<void> => this.client.call('hotkey.press', { action }),
    /** Once the app records a shortcut, the chord it gets: `{ modifiers: 'Ctrl, Alt', key: 'K' }` (HotkeyModifiers). */
    record: async (chord: { modifiers: string; key: string }, timeoutMs = ANSWER_TIMEOUT_MS): Promise<void> => {
      await eventually(async () => (await this.client.call<{ hotkey: unknown }>('pending')).hotkey || undefined, {
        timeoutMs,
        message: () => `The app recorded no shortcut within ${timeoutMs} ms.`,
      });
      const { delivered } = await this.client.call<{ delivered: boolean }>('hotkey.record', chord);
      if (!delivered) throw new Error('The shortcut recording ended before it got the chord.');
    },
  };

  readonly dialogs = {
    answer: (button: string): Promise<{ delivered: boolean }> => this.client.call('dialog.answer', { button }),
    /** The dialog the app is waiting on an answer for, once it asks (EngineDialogs). */
    waitFor: (timeoutMs = ANSWER_TIMEOUT_MS): Promise<DialogInfo> =>
      eventually(async () => (await this.client.call<{ dialog: DialogInfo | null }>('pending')).dialog ?? undefined, {
        timeoutMs,
        message: () => `The app asked no question within ${timeoutMs} ms.`,
      }),
  };

  readonly picker = {
    answer: (folder: string | null): Promise<{ delivered: boolean }> => this.client.call('picker.answer', { folder }),
  };

  protected constructor(
    /** The OS's client this is a run of. */
    readonly target: ClientTarget,
    readonly client: EngineClient,
    readonly sandbox: Sandbox,
    readonly process: ChildProcess,
    readonly artifactsDir: string,
  ) {}

  /**
   * Starts a client's test build in the sandbox with the engine on (`--ui-test-control`) and waits until its UI has
   * applied its first state. A client whose engine differs launches its own subclass from its ClientTarget.
   */
  static async launch(target: ClientTarget, sandbox: Sandbox, options: LaunchOptions): Promise<TrayClient> {
    fs.mkdirSync(options.artifactsDir, { recursive: true });
    // A start before this one (a test that restarts the app) left its announcement: wait for the new one.
    fs.rmSync(path.join(sandbox.controlDir, ANNOUNCEMENT), { force: true });
    const output = fs.openSync(path.join(options.artifactsDir, 'app-output.log'), 'a');
    const args = ['--ui-test-control', sandbox.controlDir, '--ui-test-artifacts-dir', options.artifactsDir,
      ...(options.extraArgs ?? [])];
    const child = spawn(target.executable(), args, {
      cwd: sandbox.home,
      env: processEnv(sandbox),
      stdio: ['ignore', output, output],
      windowsHide: false,
    });
    fs.closeSync(output);

    const startTimeout = options.startTimeoutMs ?? START_TIMEOUT_MS;
    try {
      const address = await waitForAnnouncement(sandbox.controlDir, child, startTimeout);
      const client = await EngineClient.connect(address);
      const app = new TrayClient(target, client, sandbox, child, options.artifactsDir);
      await app.waitForStarted(startTimeout);
      return app;
    } catch (error) {
      killTree(child);
      throw error;
    }
  }

  window(name: WindowName): AppWindow {
    return new AppWindow(this.client, name);
  }

  /** A control in any window. */
  byId(id: string): Locator {
    return new Locator(this.client, { path: [id] });
  }

  windows(): Promise<WindowInfo[]> {
    return this.client.call('windows');
  }

  /** The names of the windows open now. */
  async windowNames(): Promise<WindowName[]> {
    return (await this.windows()).map((window) => window.name);
  }

  /** A window's title and size, or undefined while it is not open. */
  async windowInfo(name: WindowName): Promise<WindowInfo | undefined> {
    return (await this.windows()).find((window) => window.name === name);
  }

  /** Waits until the app has a window of that name. */
  async waitForWindow(name: WindowName, timeoutMs = ANSWER_TIMEOUT_MS): Promise<AppWindow> {
    await eventually(async () => (await this.windowInfo(name)) ? true : undefined, {
      timeoutMs,
      message: async () => `No window '${name}' within ${timeoutMs} ms; open: ${(await this.windowNames()).join(', ')}.`,
    });
    return this.window(name);
  }

  /** The journal entries received so far that match (`{ action: 'card-hidden' }`), in order. */
  journal(filter: JournalFilter = {}): JournalEntry[] {
    const fields = Object.entries(filter) as Array<[keyof JournalFilter, string]>;
    return this.client.journal.filter((entry) => fields.every(([field, value]) => entry[field] === value));
  }

  /** A mark in the journal, to tell a test's phases apart when reading it. */
  note(text: string): Promise<JournalEntry> {
    return this.client.call('note', { text });
  }

  /** The engine's own actions so far, as "action window:target" lines (for asserting what a test did). */
  engineActions(): string[] {
    return this.journal({ origin: 'engine', kind: 'action' })
      .map((entry) => `${entry.action} ${entry.window ?? ''}:${entry.target ?? ''}`);
  }

  /** Quits the app the way `agents-toolkit --exit` does, and kills it if it does not end in time. */
  async stop(): Promise<void> {
    if (this.process.exitCode === null) {
      try {
        await this.client.call('exit', {}, 5_000);
      } catch {
        // The app may already be going away; it is killed below if it does not end.
      }
      if (!(await waitForExit(this.process, EXIT_TIMEOUT_MS))) killTree(this.process);
    }
    this.client.close();
  }

  private async waitForStarted(timeoutMs: number): Promise<void> {
    let started = false;
    // Started, and the first refresh applied: before it the card has no tiles and New agent no subscription.
    await eventually(async () => {
      const hello = await this.client.call<{ started: boolean; loaded?: boolean }>('hello');
      started = hello.started;
      return hello.started && hello.loaded ? true : undefined;
    }, {
      timeoutMs,
      message: () => `The app's UI did not ${started ? 'load its first state' : 'start'} within ${timeoutMs} ms.`,
    });
  }
}

/** The engine's address once it announced itself in `<control>/engine.json`; fails at once if the app exits first. */
async function waitForAnnouncement(controlDir: string, child: ChildProcess, timeoutMs: number): Promise<string> {
  const file = path.join(controlDir, ANNOUNCEMENT);
  return eventually(() => {
    if (child.exitCode !== null) throw new Error(`The app exited with ${child.exitCode} before its engine started.`);
    if (!fs.existsSync(file)) return undefined;

    const announcement = JSON.parse(fs.readFileSync(file, 'utf8')) as { address: string; protocol: number };
    if (announcement.protocol !== ENGINE_PROTOCOL) throw new Error(`Engine protocol ${announcement.protocol} is not supported.`);
    return announcement.address;
  }, { timeoutMs, message: () => `The engine did not announce itself in ${file} within ${timeoutMs} ms.` });
}
