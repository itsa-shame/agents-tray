import { spawn, spawnSync, type ChildProcess } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { EngineClient, type JournalEntry } from './engineClient';
import { AppWindow, Locator } from './locator';
import { appExecutable, isWindows } from './paths';
import { processEnv, type Sandbox } from './sandbox';

/** An entry of a menu the app showed (MenuData in AgentsTray.TestEngine). */
export interface MenuItem {
  readonly type: 'command' | 'submenu' | 'separator';
  readonly text?: string;
  readonly checked?: boolean;
  readonly enabled?: boolean;
  readonly items?: readonly MenuItem[];
}

/** A question the app asked (EngineDialogs): its kind (`alert`, `confirm`, `choose`), texts and buttons. */
export interface DialogInfo {
  readonly dialog: string;
  readonly title: string;
  readonly message: string;
  readonly buttons: readonly string[];
}

export interface WindowInfo {
  readonly name: string;
  readonly title?: string;
  readonly page?: string;
  readonly width?: number;
  readonly height?: number;
}

export interface LaunchOptions {
  /** Where the journal, screenshots and the app's output go. */
  readonly artifactsDir: string;
  readonly extraArgs?: readonly string[];
  readonly startTimeoutMs?: number;
}

const ANNOUNCEMENT = 'engine.json';
const POLL_MS = 100;
const EXIT_TIMEOUT_MS = 10_000;
/** The first start after a rebuild can take half a minute on Windows (new files are scanned before they load). */
const START_TIMEOUT_MS = 60_000;

/** The test build running in a sandbox, driven through its engine. */
export class TrayApp {
  readonly tray = {
    /** A click on the tray icon (opens the card). */
    activate: (): Promise<void> => this.client.call('tray.activate'),
    /** A right click on the tray icon; the menu the app built. */
    menu: (): Promise<MenuItem[]> => this.client.call('tray.menu'),
    /** Chooses an entry of the last tray menu by its texts, submenus first. */
    invoke: (path: readonly string[]): Promise<void> => this.client.call('tray.invoke', { path }),
  };

  readonly dialogs = {
    answer: (button: string): Promise<{ delivered: boolean }> => this.client.call('dialog.answer', { button }),
    /** The dialog the app is waiting on an answer for, once it asks (EngineDialogs). */
    waitFor: async (timeoutMs = 10_000): Promise<DialogInfo> => {
      const deadline = Date.now() + timeoutMs;
      for (;;) {
        const pending = await this.client.call<{ dialog: DialogInfo | null }>('pending');
        if (pending.dialog) return pending.dialog;
        if (Date.now() > deadline) throw new Error(`The app asked no question within ${timeoutMs} ms.`);
        await sleep(POLL_MS);
      }
    },
  };

  readonly picker = {
    answer: (folder: string | null): Promise<{ delivered: boolean }> => this.client.call('picker.answer', { folder }),
  };

  private constructor(
    readonly client: EngineClient,
    readonly sandbox: Sandbox,
    readonly process: ChildProcess,
    readonly artifactsDir: string,
  ) {}

  static async launch(sandbox: Sandbox, options: LaunchOptions): Promise<TrayApp> {
    fs.mkdirSync(options.artifactsDir, { recursive: true });
    const output = fs.openSync(path.join(options.artifactsDir, 'app-output.log'), 'a');
    const args = ['--ui-test-control', sandbox.controlDir, '--ui-test-artifacts-dir', options.artifactsDir,
      ...(options.extraArgs ?? [])];
    const child = spawn(appExecutable(), args, {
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
      const app = new TrayApp(client, sandbox, child, options.artifactsDir);
      await app.waitForStarted(startTimeout);
      return app;
    } catch (error) {
      killTree(child);
      throw error;
    }
  }

  window(name: string): AppWindow {
    return new AppWindow(this.client, name);
  }

  /** A control in any window. */
  byId(id: string): Locator {
    return new Locator(this.client, { path: [id] });
  }

  windows(): Promise<WindowInfo[]> {
    return this.client.call('windows');
  }

  /** Waits until the app has a window of that name (card, history, settings). */
  async waitForWindow(name: string, timeoutMs = 10_000): Promise<AppWindow> {
    const deadline = Date.now() + timeoutMs;
    for (;;) {
      const windows = await this.windows();
      if (windows.some((window) => window.name === name)) return this.window(name);
      if (Date.now() > deadline) {
        throw new Error(`No window '${name}' within ${timeoutMs} ms; open: ${windows.map((w) => w.name).join(', ')}.`);
      }
      await sleep(POLL_MS);
    }
  }

  /** A mark in the journal, to tell a test's phases apart when reading it. */
  note(text: string): Promise<JournalEntry> {
    return this.client.call('note', { text });
  }

  /** The engine's own actions so far, as "action target" lines (for asserting what a test did). */
  engineActions(): string[] {
    return this.client.journal
      .filter((entry) => entry.origin === 'engine' && entry.kind === 'action')
      .map((entry) => `${entry.action} ${entry.window ?? ''}:${entry.target ?? ''}`);
  }

  /** Quits the app the way `agents-tray --exit` does, and kills it if it does not end in time. */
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
    const deadline = Date.now() + timeoutMs;
    for (;;) {
      // Started, and the first refresh applied: before it the card has no tiles and New agent no subscription.
      const hello = await this.client.call<{ started: boolean; loaded?: boolean }>('hello');
      if (hello.started && hello.loaded) return;
      if (Date.now() > deadline) {
        throw new Error(`The app's UI did not ${hello.started ? 'load its first state' : 'start'} within ${timeoutMs} ms.`);
      }
      await sleep(POLL_MS);
    }
  }
}

async function waitForAnnouncement(controlDir: string, child: ChildProcess, timeoutMs: number): Promise<string> {
  const file = path.join(controlDir, ANNOUNCEMENT);
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    if (child.exitCode !== null) throw new Error(`The app exited with ${child.exitCode} before its engine started.`);
    if (fs.existsSync(file)) {
      const announcement = JSON.parse(fs.readFileSync(file, 'utf8')) as { address: string; protocol: number };
      if (announcement.protocol !== 1) throw new Error(`Engine protocol ${announcement.protocol} is not supported.`);
      return announcement.address;
    }
    if (Date.now() > deadline) throw new Error(`The engine did not announce itself in ${file} within ${timeoutMs} ms.`);
    await sleep(POLL_MS);
  }
}

function waitForExit(child: ChildProcess, timeoutMs: number): Promise<boolean> {
  if (child.exitCode !== null) return Promise.resolve(true);

  return new Promise((resolve) => {
    const timer = setTimeout(() => resolve(false), timeoutMs);
    child.once('exit', () => {
      clearTimeout(timer);
      resolve(true);
    });
  });
}

function killTree(child: ChildProcess): void {
  if (child.pid === undefined || child.exitCode !== null) return;
  if (isWindows) {
    spawnSync('taskkill', ['/PID', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
  } else {
    child.kill('SIGKILL');
  }
}

function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}
