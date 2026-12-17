import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';
import { byTop, type SelectOption, selectOptions, SettingsWindow } from './settings-window';
import type { Sheet, SheetName } from './sheet';

/** An agent as the page's Agent select names it (AgentKind). */
export type AgentChoice = 'Claude' | 'Codex' | 'Antigravity';

/** A row of the installs table as the page binds it (InstallRow). */
export interface InstallRowModel {
  readonly Executable: string;
  readonly Method: string;
  readonly Version: string;
  readonly IsTray: boolean;
  readonly IsOnPath: boolean;
  readonly IsSelected: boolean;
}

const ROW_TIMEOUT_MS = 15_000;
const FEED_TIMEOUT_MS = 20_000;
const POLL_MS = 250;

/**
 * Settings › Agents › Installations, driven by the ids in docs/testing/harness/ui-ids.md: the agent select, the installs
 * table (`install:<executable>` rows) with Install…, Switch version… and Uninstall… over it, each opening its sheet
 * (docs/settings-sheets/PLAN.md: the method or the version with the command it runs, then the wait for the scan), the
 * freeze and the drift warning of a frozen agent that moved on.
 */
export class InstallationsPage {
  readonly settings: SettingsWindow;
  /** Once a server is stored: the machine whose agents' CLIs the page shows (options: machine ids, `local` first). */
  readonly machine: Locator;
  /** A server that is not connected: why, over its last data. */
  readonly machineNote: Locator;
  /** The installs table's label: "Found on this computer:" / "Found on build box:". */
  readonly installsField: Locator;
  readonly agent: Locator;
  readonly rescan: Locator;
  readonly notInstalled: Locator;
  readonly installsHelp: Locator;
  /** In the Uninstall sheet. */
  readonly uninstallHelp: Locator;
  /** Uninstall… over the table: its sheet for the selected install. */
  readonly uninstall: Locator;
  /** The Uninstall sheet's Uninstall: the terminal starts. */
  readonly uninstallRun: Locator;
  /** In the Install sheet. */
  readonly installMethod: Locator;
  /** Install… over the table, while the agent has no install: its sheet. */
  readonly install: Locator;
  /** The Install sheet's Install: the terminal starts. */
  readonly installRun: Locator;
  /** In the Install sheet. */
  readonly installHelp: Locator;
  /** In the Switch version sheet. */
  readonly target: Locator;
  /** Switch version… over the table: its sheet for the selected install. */
  readonly switchButton: Locator;
  /** The Switch version sheet's Switch: the terminal starts. */
  readonly switchRun: Locator;
  /** In the Switch version sheet. */
  readonly feedStatus: Locator;
  /** In the Switch version sheet. */
  readonly switchHelp: Locator;
  /** A sheet's result once the scan shows it ("Codex 0.172.0 is installed."). */
  readonly sheetDone: Locator;
  /** The Updates title (`isMatch` while a settings search hits it). */
  readonly updatesTitle: Locator;
  readonly freeze: Locator;
  readonly freezeHelp: Locator;
  readonly updatesNote: Locator;
  /** A frozen agent that moved on: the warning, Switch back to …, Keep …. */
  readonly drift: Locator;
  readonly driftText: Locator;
  readonly switchBack: Locator;
  readonly keep: Locator;
  private readonly window: AppWindow;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    this.window = this.settings.window;
    const id = (name: string): Locator => this.window.byId(name);
    this.machine = id('versions-machine');
    this.machineNote = id('versions-machine-note');
    this.installsField = id('versions-installs-field');
    this.agent = id('versions-agent');
    this.rescan = id('versions-rescan');
    this.notInstalled = id('versions-not-installed');
    this.installsHelp = id('versions-installs-help');
    this.uninstallHelp = id('versions-uninstall-help');
    this.uninstall = id('versions-uninstall');
    this.uninstallRun = id('versions-uninstall-run');
    this.installMethod = id('versions-install-method');
    this.install = id('versions-install');
    this.installRun = id('versions-install-run');
    this.installHelp = id('versions-install-help');
    this.target = id('versions-target');
    this.switchButton = id('versions-switch');
    this.switchRun = id('versions-switch-run');
    this.sheetDone = id('versions-sheet-done');
    this.feedStatus = id('versions-feed-status');
    this.switchHelp = id('versions-switch-help');
    this.updatesTitle = id('versions-updates-title');
    this.freeze = id('versions-freeze');
    this.freezeHelp = id('versions-freeze-help');
    this.updatesNote = id('versions-updates-note');
    this.drift = id('versions-drift');
    this.driftText = id('versions-drift-text');
    this.switchBack = id('versions-switch-back');
    this.keep = id('versions-keep');
  }

  get ok(): Locator { return this.settings.ok; }
  get apply(): Locator { return this.settings.apply; }
  get cancel(): Locator { return this.settings.cancel; }
  get sheet(): Sheet { return this.settings.sheet; }

  /** Opens the settings from the tray menu and goes to Agents › Installations. */
  async open(): Promise<this> {
    await this.settings.open('Versions');
    await this.agent.waitFor({ state: 'visible' });
    return this;
  }

  /** Opens the page on an agent, once its freeze can be changed (the scan is done). */
  async openOn(agent: AgentChoice): Promise<this> {
    await this.open();
    await this.chooseAgent(agent);
    await this.freeze.waitFor({ state: 'enabled' });
    return this;
  }

  async chooseAgent(agent: AgentChoice): Promise<void> {
    await this.agent.select(agent);
  }

  /** The agent select's options (value and text). */
  async agentOptions(): Promise<SelectOption[]> {
    return selectOptions(await this.agent.query());
  }

  async options(select: Locator): Promise<SelectOption[]> {
    return selectOptions(await select.query());
  }

  /** Picks a version for the selected install once the feed has put it in the list (it loads after the scan). */
  async selectTarget(version: string, timeoutMs = FEED_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.options(this.target)).some((option) => option.value === version) || undefined, {
      timeoutMs,
      intervalMs: POLL_MS,
      message: async () => `The version list never offered ${version}: ${JSON.stringify(await this.options(this.target))}`,
    });
    await this.target.select(version);
  }

  row(executable: string): Locator {
    return this.window.byId(`install:${executable}`);
  }

  /** Selects an install's row (a tap on its path). */
  async selectRow(executable: string): Promise<void> {
    await this.row(executable).byId('path').click();
  }

  /** The installs table's rows as shown, top to bottom. */
  async rows(): Promise<InstallRowModel[]> {
    const rows = await this.window.byId('versions-installs').byId('install:*').queryAll();
    return byTop(rows).map((row) => row.model as unknown as InstallRowModel);
  }

  /** Waits until a row of the table matches (each field given equals the row's). */
  async waitForRow(match: Partial<InstallRowModel>, timeoutMs = ROW_TIMEOUT_MS): Promise<InstallRowModel> {
    const fields = Object.entries(match) as Array<[keyof InstallRowModel, unknown]>;
    return eventually(async () => (await this.rows()).find((row) => fields.every(([key, value]) => row[key] === value)), {
      timeoutMs,
      intervalMs: POLL_MS,
      message: async () => `No install row matched ${JSON.stringify(match)} within ${timeoutMs} ms: ` +
        JSON.stringify(await this.rows()),
    });
  }

  /** A label's text once it has one (help lines are filled after the scan and the feed). */
  async textOf(label: Locator, timeoutMs = 10_000): Promise<string> {
    const props = await label.waitFor({ state: 'visible', timeoutMs });
    return props?.text ?? '';
  }

  /** Install…: its sheet, with the methods and the command the picked one runs. */
  async openInstall(): Promise<void> {
    await this.openSheet(this.install, 'install');
  }

  /** Switch version… for the selected install: its sheet, with the versions and the feed's state. */
  async openSwitch(): Promise<void> {
    await this.openSheet(this.switchButton, 'switch');
  }

  /** Uninstall… for the selected install: its sheet, with what removing it does. */
  async openUninstall(): Promise<void> {
    await this.openSheet(this.uninstall, 'uninstall');
  }

  /** Cancel or Close on whichever sheet is open; nothing when none is. */
  async closeSheet(): Promise<void> {
    for (const name of ['install', 'switch', 'uninstall'] as const) {
      if ((await this.sheet.card(name).query())?.visible) {
        await this.sheet.dismiss(name);
        return;
      }
    }
  }

  /** Selects the install, opens Switch version…, picks the version, checks the command, clicks Switch (no wait after). */
  async startSwitch(executable: string, version: string, expected: { text?: string; contains?: string }): Promise<void> {
    await this.closeSheet();
    await this.selectRow(executable);
    await this.openSwitch();
    await this.selectTarget(version);
    await this.switchHelp.waitFor({ state: 'visible', ...expected });
    await this.switchRun.click();
  }

  private async openSheet(button: Locator, name: SheetName): Promise<void> {
    await this.closeSheet();
    await button.waitFor({ state: 'enabled' });
    await button.click();
    await this.sheet.waitOpen(name);
  }

  /** Ticks or unticks Freeze updates (drafted: Apply turns on), then OK. */
  async setFrozen(frozen: boolean): Promise<void> {
    await this.freeze.waitFor({ match: { isChecked: !frozen } });
    await this.freeze.click();
    await this.freeze.waitFor({ match: { isChecked: frozen } });
    await this.apply.waitFor({ state: 'enabled' });
    await this.ok.click();
  }
}
