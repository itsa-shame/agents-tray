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

/** A kind of entries a copy to another agent carries (`transfer-kind:<kind>`). */
export type TransferKind = 'skills' | 'rules' | 'servers' | 'instructions';

/**
 * The copy to another agent under the table (`transfer-form`): the subscription written to (options: subscription
 * keys), the kinds to tick, the changes they make there with each one's notes on the lines under it, Copy, what it did.
 */
export class TransferForm {
  readonly form: Locator;
  readonly title: Locator;
  readonly target: Locator;
  readonly changes: Locator;
  readonly nothing: Locator;
  readonly error: Locator;
  readonly done: Locator;
  readonly apply: Locator;
  readonly cancel: Locator;

  constructor(private readonly window: AppWindow) {
    this.form = window.byId('transfer-form');
    this.title = window.byId('transfer-form-title');
    this.target = window.byId('transfer-form-target');
    this.changes = window.byId('transfer-form-changes');
    this.nothing = window.byId('transfer-form-nothing');
    this.error = window.byId('transfer-form-error');
    this.done = window.byId('transfer-form-done');
    this.apply = window.byId('transfer-form-apply');
    this.cancel = window.byId('transfer-form-cancel');
  }

  kind(kind: TransferKind): Locator {
    return this.window.byId(`transfer-kind:${kind}`);
  }

  /** The listed changes ("added · skill review"), without the notes under them. */
  async changeLines(): Promise<string[]> {
    return (await this.lines()).filter((line) => !line.startsWith(' '));
  }

  /** Every line: a change, then what the target agent will not honour of it, indented. */
  async lines(): Promise<string[]> {
    const text = (await this.changes.query())?.text ?? '';
    return text.split(/\r?\n/).filter((line) => line.length > 0);
  }
}

/** What a Codex or Antigravity subscription's folder starts with (`seed:<key>`). */
export type SeedItem = 'claude-settings' | 'claude-instructions' | 'claude-rules' | 'claude-skills' | 'claude-agents' |
  'claude-commands' | 'claude-output-styles' | 'claude-mcp' | 'codex-config' | 'codex-instructions' | 'codex-skills' |
  'codex-prompts' | 'codex-rules' | 'agy-settings' | 'agy-mcp' | (string & {});

/**
 * The Codex / Antigravity form: the name, Antigravity's risk note, what the folder starts with, the other
 * subscriptions it takes skills, rules and MCP servers from (`source:<id>`) with what that would copy, the common
 * memory's switch, Add and sign in.
 */
export class FolderForm {
  readonly name: Locator;
  readonly warning: Locator;
  readonly confirm: Locator;
  /** What the ticked sources would copy, a change to a line. */
  readonly sourcesPreview: Locator;
  readonly sourcesNothing: Locator;
  /** Connect to common memory (`isChecked`), ticked at first. */
  readonly memory: Locator;

  constructor(private readonly window: AppWindow) {
    this.name = window.byId('folder-form-name');
    this.warning = window.byId('folder-form-warning');
    this.confirm = window.byId('folder-form-confirm');
    this.sourcesPreview = window.byId('folder-form-sources-preview');
    this.sourcesNothing = window.byId('folder-form-sources-nothing');
    this.memory = window.byId('folder-form-memory');
  }

  seed(item: SeedItem): Locator {
    return this.window.byId(`seed:${item}`);
  }

  /** A subscription of the machine as a source: its check box, by its id. */
  source(id: string): Locator {
    return this.window.byId(`source:${id}`);
  }

  /** The preview's lines, notes included. */
  async sourceLines(): Promise<string[]> {
    const text = (await this.sourcesPreview.query())?.text ?? '';
    return text.split(/\r?\n/).filter((line) => line.length > 0);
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
  /** Copy to another agent…: opens the form for the selected subscription. */
  readonly transfer: Locator;
  readonly transferForm: TransferForm;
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
    this.transfer = window.byId('subscriptions-transfer');
    this.transferForm = new TransferForm(window);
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
