import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import type { AgentChoice } from './installations-page';
import { SettingsWindow } from './settings-window';

/** A row of the subscriptions table. */
export interface SubscriptionRow {
  readonly Name: string;
  readonly Plan: string;
  readonly IsDefault: boolean;
  readonly IsSelected: boolean;
  readonly IsEditing: boolean;
}

/** The sync with the master under the table (`sync-form`): items to tick, the changes they make, Sync, what it did. */
export class SyncForm {
  readonly form: Locator;
  readonly title: Locator;
  readonly changes: Locator;
  readonly nothing: Locator;
  readonly error: Locator;
  readonly done: Locator;
  readonly apply: Locator;
  readonly cancel: Locator;

  constructor(private readonly window: AppWindow) {
    this.form = window.byId('sync-form');
    this.title = window.byId('sync-form-title');
    this.changes = window.byId('sync-form-changes');
    this.nothing = window.byId('sync-form-nothing');
    this.error = window.byId('sync-form-error');
    this.done = window.byId('sync-form-done');
    this.apply = window.byId('sync-form-apply');
    this.cancel = window.byId('sync-form-cancel');
  }

  /** An item's check box (`seed:<key>`). */
  item(key: SeedItem): Locator {
    return this.window.byId(`seed:${key}`);
  }

  /** The listed changes, one "kind · path" a line. */
  async changeLines(): Promise<string[]> {
    const text = (await this.changes.query())?.text ?? '';
    return text.split(/\r?\n/).filter((line) => line.length > 0);
  }
}

/** What a Codex or Antigravity subscription's folder starts with (`seed:<key>`). */
export type SeedItem = 'claude-settings' | 'claude-instructions' | 'claude-rules' | 'claude-skills' | 'claude-agents' |
  'claude-commands' | 'claude-output-styles' | 'claude-mcp' | 'codex-config' | 'codex-instructions' | 'codex-skills' |
  'codex-prompts' | 'codex-rules' | 'agy-settings' | 'agy-mcp' | (string & {});

/** The Codex / Antigravity form: the name, Antigravity's risk note, what the folder starts with, Add and sign in. */
export class FolderForm {
  readonly name: Locator;
  readonly warning: Locator;
  readonly confirm: Locator;

  constructor(private readonly window: AppWindow) {
    this.name = window.byId('folder-form-name');
    this.warning = window.byId('folder-form-warning');
    this.confirm = window.byId('folder-form-confirm');
  }

  seed(item: SeedItem): Locator {
    return this.window.byId(`seed:${item}`);
  }

  /** Names the subscription and adds it (its folder is seeded, then the sign-in starts). */
  async add(name: string): Promise<void> {
    await this.name.fill(name);
    await this.confirm.click();
  }
}

/**
 * Settings › Agents › Subscriptions: the agent select, the table (`subscription:<id>` with `default`, `name`, `plan`),
 * "+ − ✎", the help, and the forms under the table.
 */
/** The browser profile under the table: options are `browser/folder` (`chrome/Profile 2`), none is ``. */
export class BrowserSection {
  readonly section: Locator;
  readonly profile: Locator;
  readonly open: Locator;
  readonly create: Locator;
  readonly help: Locator;
  readonly none: Locator;

  constructor(window: AppWindow) {
    this.section = window.byId('subscriptions-browser');
    this.profile = window.byId('subscriptions-browser-profile');
    this.open = window.byId('subscriptions-open-browser');
    this.create = window.byId('subscriptions-new-browser-profile');
    this.help = window.byId('subscriptions-browser-help');
    this.none = window.byId('subscriptions-no-browsers');
  }

  /** Drafts the profile (OK saves it). */
  async choose(value: string): Promise<void> {
    await this.profile.select(value);
    await this.profile.waitFor({ match: { selectedValue: value } });
  }
}

export class SubscriptionsPage {
  readonly settings: SettingsWindow;
  /** Once a server is stored: the machine whose subscriptions the page shows (options: machine ids, `local` first). */
  readonly machine: Locator;
  /** A server that is not connected: why, over its last data. */
  readonly machineNote: Locator;
  readonly agent: Locator;
  readonly add: Locator;
  readonly remove: Locator;
  readonly rename: Locator;
  /** The master: make the selected subscription the master, take from it, give to it. */
  readonly makeMaster: Locator;
  readonly takeFromMaster: Locator;
  readonly giveToMaster: Locator;
  /** Why the last master change was refused. */
  readonly error: Locator;
  readonly help: Locator;
  readonly folderForm: FolderForm;
  readonly syncForm: SyncForm;
  /** The selected subscription's browser profile (this computer's): the select, Open browser, New profile, the help. */
  readonly browser: BrowserSection;
  /** The selected subscription's shared memory switch (`isChecked`) and the line under it. */
  readonly memoryConnect: Locator;
  readonly memoryHelp: Locator;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    const window = this.settings.window;
    this.machine = window.byId('subscriptions-machine');
    this.machineNote = window.byId('subscriptions-machine-note');
    this.agent = window.byId('subscriptions-agent');
    this.add = window.byId('subscriptions-add');
    this.remove = window.byId('subscriptions-remove');
    this.rename = window.byId('subscriptions-rename');
    this.makeMaster = window.byId('subscriptions-make-master');
    this.takeFromMaster = window.byId('subscriptions-take-from-master');
    this.giveToMaster = window.byId('subscriptions-give-to-master');
    this.error = window.byId('subscriptions-error');
    this.help = window.byId('subscriptions-help');
    this.folderForm = new FolderForm(window);
    this.syncForm = new SyncForm(window);
    this.browser = new BrowserSection(window);
    this.memoryConnect = window.byId('subscriptions-memory-connect');
    this.memoryHelp = window.byId('subscriptions-memory-help');
  }

  get ok(): Locator { return this.settings.ok; }

  /** Opens the settings from the tray menu on Agents › Subscriptions. */
  async open(): Promise<this> {
    await this.settings.open('Subscriptions');
    return this;
  }

  /** The window the app opened itself on a subscription form (the card's "+" for a signed-in agent). */
  async attach(): Promise<this> {
    await this.settings.attach();
    return this;
  }

  async chooseAgent(agent: AgentChoice): Promise<void> {
    await this.agent.select(agent);
  }

  row(id: string): Locator {
    return this.settings.byId(`subscription:${id}`);
  }

  /** Selects a subscription's row (a tap on its name). */
  async selectRow(id: string): Promise<void> {
    await this.row(id).byId('name').click();
  }

  /** The table's rows as shown, top to bottom. */
  rows(): Promise<Array<SubscriptionRow & { readonly id: string }>> {
    return this.settings.rows<SubscriptionRow>('subscriptions-rows', 'subscription');
  }
}
