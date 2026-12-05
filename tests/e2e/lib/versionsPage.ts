import * as path from 'node:path';
import type { TrayApp } from './app';
import type { Hub } from './hub';
import type { AppWindow, ElementProps, Locator } from './locator';

/** Windows PowerShell as the app finds it on the sandbox's PATH. */
export const POWERSHELL = path.join(process.env.SystemRoot ?? 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0',
  'powershell.exe');

/** An agent's own installer as a command line the app shows and runs: the URL is the hub's copy of the vendor's. */
export function scriptCommandLine(hubUrl: string, url: string): string {
  return `${POWERSHELL} -NoProfile -ExecutionPolicy Bypass -Command 'irm ${url.replace('https://', `${hubUrl}net/`)} | iex'`;
}

/** A command line the app gave the terminal (the wt stand-in's record). */
export interface TerminalRequest {
  readonly folder: string;
  readonly program: string;
  readonly arguments: readonly string[];
}

/** Every terminal the app opened so far, in order. */
export function terminalRequests(hub: Hub): TerminalRequest[] {
  return hub.sink('terminal').map((record) => record.body as TerminalRequest);
}

/** An agent as the page's Agent select names it (AgentKind). */
export type AgentKind = 'Claude' | 'Codex' | 'Antigravity';

/** A row of the installs table as the page binds it (InstallRow). */
export interface InstallRowModel {
  readonly Executable: string;
  readonly Method: string;
  readonly Version: string;
  readonly IsTray: boolean;
  readonly IsOnPath: boolean;
  readonly IsSelected: boolean;
}

export interface SelectOptionProps {
  readonly value: string;
  readonly text: string;
}

/**
 * Settings › Agents › Installations, driven through the engine by the ids in docs/testing/harness/ui-ids.md: the agent
 * select, the installs table (`install:<executable>` rows), the install, switch and uninstall lines and buttons, the
 * freeze.
 */
export class VersionsPage {
  readonly agent: Locator;
  readonly rescan: Locator;
  readonly notInstalled: Locator;
  readonly installsHelp: Locator;
  readonly uninstallHelp: Locator;
  readonly uninstall: Locator;
  readonly installMethod: Locator;
  readonly install: Locator;
  readonly installHelp: Locator;
  readonly target: Locator;
  readonly switchButton: Locator;
  readonly feedStatus: Locator;
  readonly switchHelp: Locator;
  readonly freeze: Locator;
  readonly freezeHelp: Locator;
  readonly updatesNote: Locator;
  /** A frozen agent that moved on: the warning, Switch back to …, Keep …. */
  readonly drift: Locator;
  readonly driftText: Locator;
  readonly switchBack: Locator;
  readonly keep: Locator;
  readonly ok: Locator;
  readonly apply: Locator;
  readonly cancel: Locator;

  private constructor(readonly window: AppWindow) {
    const id = (name: string): Locator => window.byId(name);
    this.agent = id('versions-agent');
    this.rescan = id('versions-rescan');
    this.notInstalled = id('versions-not-installed');
    this.installsHelp = id('versions-installs-help');
    this.uninstallHelp = id('versions-uninstall-help');
    this.uninstall = id('versions-uninstall');
    this.installMethod = id('versions-install-method');
    this.install = id('versions-install');
    this.installHelp = id('versions-install-help');
    this.target = id('versions-target');
    this.switchButton = id('versions-switch');
    this.feedStatus = id('versions-feed-status');
    this.switchHelp = id('versions-switch-help');
    this.freeze = id('versions-freeze');
    this.freezeHelp = id('versions-freeze-help');
    this.updatesNote = id('versions-updates-note');
    this.drift = id('versions-drift');
    this.driftText = id('versions-drift-text');
    this.switchBack = id('versions-switch-back');
    this.keep = id('versions-keep');
    this.ok = id('settings-ok');
    this.apply = id('settings-apply');
    this.cancel = id('settings-cancel');
  }

  /** Opens the settings from the tray menu and goes to Agents › Installations. */
  static async open(app: TrayApp): Promise<VersionsPage> {
    await app.tray.menu();
    await app.tray.invoke(['Settings…']);
    const settings = await app.waitForWindow('settings');
    await settings.byId('settings-nav:Versions').click();
    const page = new VersionsPage(settings);
    await page.agent.waitFor({ state: 'visible' });
    return page;
  }

  async chooseAgent(agent: AgentKind): Promise<void> {
    await this.agent.select(agent);
  }

  /** The agent select's options (value and text). */
  async agentOptions(): Promise<SelectOptionProps[]> {
    return options(await this.agent.query());
  }

  async options(select: Locator): Promise<SelectOptionProps[]> {
    return options(await select.query());
  }

  /** Picks a version for the selected install once the feed has put it in the list (it loads after the scan). */
  async selectTarget(version: string, timeoutMs = 20_000): Promise<void> {
    const deadline = Date.now() + timeoutMs;
    while (!(await this.options(this.target)).some((option) => option.value === version)) {
      if (Date.now() > deadline) {
        throw new Error(`The version list never offered ${version}: ${JSON.stringify(await this.options(this.target))}`);
      }
      await new Promise((resolve) => setTimeout(resolve, 250));
    }
    await this.target.select(version);
  }

  row(executable: string): Locator {
    return this.window.byId(`install:${executable}`);
  }

  /** The installs table's rows as shown, top to bottom. */
  async rows(): Promise<InstallRowModel[]> {
    const rows = await this.window.byId('versions-installs').byId('install:*').queryAll();
    return rows.filter((row) => row.visible)
      .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map((row) => row.model as unknown as InstallRowModel);
  }

  /** Waits until a row of the table matches (each field given equals the row's). */
  async waitForRow(match: Partial<InstallRowModel>, timeoutMs = 15_000): Promise<InstallRowModel> {
    const deadline = Date.now() + timeoutMs;
    for (;;) {
      const rows = await this.rows();
      const found = rows.find((row) => Object.entries(match).every(([key, value]) => row[key as keyof InstallRowModel] === value));
      if (found) return found;
      if (Date.now() > deadline) {
        throw new Error(`No install row matched ${JSON.stringify(match)} within ${timeoutMs} ms: ${JSON.stringify(rows)}`);
      }
      await new Promise((resolve) => setTimeout(resolve, 250));
    }
  }

  /** A label's text once it has one (help lines are filled after the scan and the feed). */
  async textOf(label: Locator, timeoutMs = 10_000): Promise<string> {
    const props = await label.waitFor({ state: 'visible', timeoutMs });
    return props?.text ?? '';
  }
}

function options(props: ElementProps | null): SelectOptionProps[] {
  return (props?.options as SelectOptionProps[] | undefined) ?? [];
}
