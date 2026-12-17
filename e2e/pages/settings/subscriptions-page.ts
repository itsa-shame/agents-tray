import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { AddSubscriptionWindow } from '../subscriptions/add-subscription-window';
import type { AgentChoice } from './installations-page';
import { SettingsWindow } from './settings-window';
import { Sheet } from './sheet';

/** A row of the subscriptions table. */
export interface SubscriptionRow {
  readonly Name: string;
  readonly Plan: string;
  readonly IsDefault: boolean;
  readonly IsSelected: boolean;
}

const PREVIEW_TIMEOUT_MS = 30_000;

/**
 * The sync with the master in its sheet (`sync`; docs/settings-sheets/PLAN.md): Choose (the items to tick, once the
 * preview came), Review (the changes they make, or that nothing would), Sync, Done (what it did).
 */
export class SyncForm {
  readonly form: Locator;
  readonly title: Locator;
  readonly changes: Locator;
  readonly nothing: Locator;
  readonly error: Locator;
  readonly done: Locator;
  readonly apply: Locator;
  /** Cancel before the sync, Close after it: the sheet's own button. */
  readonly cancel: Locator;
  readonly sheet: Sheet;

  constructor(private readonly window: AppWindow) {
    this.sheet = new Sheet(window);
    this.form = window.byId('sync-form');
    this.title = this.sheet.title;
    this.changes = window.byId('sync-form-changes');
    this.nothing = window.byId('sync-form-nothing');
    this.error = window.byId('sync-form-error');
    this.done = window.byId('sync-form-done');
    this.apply = window.byId('sync-form-apply');
    this.cancel = this.sheet.close;
  }

  /** An item's check box (`seed:<key>`), on the Choose step. */
  item(key: SeedItem): Locator {
    return this.window.byId(`seed:${key}`);
  }

  /** Next from Choose once the preview came and something is ticked: Review lists the changes. */
  async review(timeoutMs = PREVIEW_TIMEOUT_MS): Promise<void> {
    await this.sheet.next.waitFor({ state: 'enabled', timeoutMs });
    await this.sheet.next.click();
    await this.sheet.step('Review').waitFor({ match: { 'model.IsCurrent': true } });
  }

  /** Back from Review to the items. */
  async backToItems(): Promise<void> {
    await this.sheet.back.click();
    await this.sheet.step('Choose').waitFor({ match: { 'model.IsCurrent': true } });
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
 * The copy to another agent in its sheet (`transfer`): Target (the subscription written to; options: subscription
 * keys), Choose (the kinds to tick), Review (the changes they make there with each one's notes on the lines under
 * it), Copy, Done (what it did).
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
  /** Cancel before the copy, Close after it: the sheet's own button. */
  readonly cancel: Locator;
  readonly sheet: Sheet;

  constructor(private readonly window: AppWindow) {
    this.sheet = new Sheet(window);
    this.form = window.byId('transfer-form');
    this.title = this.sheet.title;
    this.target = window.byId('transfer-form-target');
    this.changes = window.byId('transfer-form-changes');
    this.nothing = window.byId('transfer-form-nothing');
    this.error = window.byId('transfer-form-error');
    this.done = window.byId('transfer-form-done');
    this.apply = window.byId('transfer-form-apply');
    this.cancel = this.sheet.close;
  }

  /** A kind's check box, on the Choose step. */
  kind(kind: TransferKind): Locator {
    return this.window.byId(`transfer-kind:${kind}`);
  }

  /** Next from Target once one is chosen: the kinds to tick. */
  async toKinds(): Promise<void> {
    await this.sheet.next.waitFor({ state: 'enabled' });
    await this.sheet.next.click();
    await this.sheet.step('Choose').waitFor({ match: { 'model.IsCurrent': true } });
  }

  /** Next from Choose once the preview came and a kind is ticked: Review lists the changes. */
  async review(timeoutMs = PREVIEW_TIMEOUT_MS): Promise<void> {
    await this.sheet.next.waitFor({ state: 'enabled', timeoutMs });
    await this.sheet.next.click();
    await this.sheet.step('Review').waitFor({ match: { 'model.IsCurrent': true } });
  }

  /** Back from Review to the kinds. */
  async backToKinds(): Promise<void> {
    await this.sheet.back.click();
    await this.sheet.step('Choose').waitFor({ match: { 'model.IsCurrent': true } });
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
 * A new subscription with a folder of its own, as the page's "+" adds it (docs/settings-sheets/PLAN.md, decision 4):
 * the Add subscription window for the page's agent, past its machine step on this computer, at its subscription form
 * (the name, Antigravity's risk note, what the folder starts with, the other subscriptions it takes skills, rules and
 * MCP servers from with what that would copy, the common memory's switch, Add).
 */
export class FolderForm {
  readonly wizard: AddSubscriptionWindow;
  readonly name: Locator;
  readonly warning: Locator;
  readonly confirm: Locator;
  /** What the ticked sources would copy, a change to a line. */
  readonly sourcesPreview: Locator;
  readonly sourcesNothing: Locator;
  /** Connect to common memory (`isChecked`), ticked at first. */
  readonly memory: Locator;

  constructor(app: TrayClient) {
    this.wizard = new AddSubscriptionWindow(app);
    this.name = this.wizard.folderName;
    this.warning = this.wizard.folderWarning;
    this.confirm = this.wizard.add;
    this.sourcesPreview = this.wizard.window.byId('add-subscription-sources-preview');
    this.sourcesNothing = this.wizard.window.byId('add-subscription-sources-nothing');
    this.memory = this.wizard.memory;
  }

  /** After "+": the window opens on this computer's row; Next goes to the form. */
  async open(): Promise<void> {
    await this.wizard.waitOpen();
    await this.wizard.chooseMachine('local');
    await this.name.waitFor({ state: 'visible' });
  }

  seed(item: SeedItem): Locator {
    return this.wizard.seed(item);
  }

  /** A subscription of the machine as a source: its check box, by its id. */
  source(id: string): Locator {
    return this.wizard.source(id);
  }

  /** The preview's lines, notes included. */
  async sourceLines(): Promise<string[]> {
    return this.wizard.sourceLines();
  }

  /** Names the subscription and adds it (its folder is seeded, then the sign-in starts); its browser step is skipped. */
  async add(name: string): Promise<void> {
    await this.wizard.addFolder(name);
    await this.wizard.skipBrowserProfile();
    await this.wizard.waitClosed();
  }
}

/** A subscription's browser profile in its sheet: options are `browser/folder` (`chrome/Profile 2`), none is ``. */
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

  /** Drafts the profile (the sheet's Save keeps it in the draft, OK saves it). */
  async choose(value: string): Promise<void> {
    await this.profile.select(value);
    await this.profile.waitFor({ match: { selectedValue: value } });
  }
}

/**
 * A subscription's sheet (`subscription`), opened by ✎ or a double click on its row: the name, and for one of this
 * computer the browser profile and Connect to common memory (`isChecked`) with the line under it; Save.
 */
export class SubscriptionSheet {
  readonly name: Locator;
  readonly save: Locator;
  readonly error: Locator;
  readonly browser: BrowserSection;
  readonly memoryConnect: Locator;
  readonly memoryHelp: Locator;

  constructor(window: AppWindow, private readonly sheet: Sheet) {
    this.name = window.byId('subscription-name');
    this.save = window.byId('subscription-save');
    this.error = window.byId('subscription-error');
    this.browser = new BrowserSection(window);
    this.memoryConnect = window.byId('subscriptions-memory-connect');
    this.memoryHelp = window.byId('subscriptions-memory-help');
  }

  /** Save: the name and the switch at once, the profile into the draft; the sheet goes. */
  async saveAndClose(): Promise<void> {
    await this.save.click();
    await this.sheet.waitClosed('subscription');
  }
}

/**
 * Settings › Agents › Subscriptions: the agent select, the table (`subscription:<id>` with `default`, `name`, `plan`),
 * "+" (the Add subscription window), "−", ✎ (the subscription's sheet), the master's and the copy's buttons (their
 * sheets) and the help.
 */
export class SubscriptionsPage {
  readonly settings: SettingsWindow;
  /** Once a server is stored: the machine whose subscriptions the page shows (options: machine ids, `local` first). */
  readonly machine: Locator;
  /** A server that is not connected: why, over its last data. */
  readonly machineNote: Locator;
  readonly agent: Locator;
  /** "+": the Add subscription window for the page's agent and machine. */
  readonly add: Locator;
  readonly remove: Locator;
  /** ✎: the selected subscription's sheet. */
  readonly edit: Locator;
  /** The master: make the selected subscription the master, take from it, give to it (their sheet). */
  readonly makeMaster: Locator;
  readonly takeFromMaster: Locator;
  readonly giveToMaster: Locator;
  /** Copy to another agent…: opens its sheet for the selected subscription. */
  readonly transfer: Locator;
  readonly transferForm: TransferForm;
  /** Why the last master change was refused. */
  readonly error: Locator;
  readonly help: Locator;
  readonly folderForm: FolderForm;
  readonly syncForm: SyncForm;
  readonly subscription: SubscriptionSheet;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    const window = this.settings.window;
    this.machine = window.byId('subscriptions-machine');
    this.machineNote = window.byId('subscriptions-machine-note');
    this.agent = window.byId('subscriptions-agent');
    this.add = window.byId('subscriptions-add');
    this.remove = window.byId('subscriptions-remove');
    this.edit = window.byId('subscriptions-rename');
    this.makeMaster = window.byId('subscriptions-make-master');
    this.takeFromMaster = window.byId('subscriptions-take-from-master');
    this.giveToMaster = window.byId('subscriptions-give-to-master');
    this.transfer = window.byId('subscriptions-transfer');
    this.transferForm = new TransferForm(window);
    this.error = window.byId('subscriptions-error');
    this.help = window.byId('subscriptions-help');
    this.folderForm = new FolderForm(app);
    this.syncForm = new SyncForm(window);
    this.subscription = new SubscriptionSheet(window, this.settings.sheet);
  }

  get ok(): Locator { return this.settings.ok; }
  get sheet(): Sheet { return this.settings.sheet; }

  /** Opens the settings from the tray menu on Agents › Subscriptions. */
  async open(): Promise<this> {
    await this.settings.open('Subscriptions');
    return this;
  }

  /** The window the app opened itself on a page. */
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

  /** Selects the row, then ✎: the subscription's sheet. */
  async openSubscription(id: string): Promise<SubscriptionSheet> {
    await this.selectRow(id);
    await this.edit.click();
    await this.sheet.waitOpen('subscription');
    return this.subscription;
  }

  /** The table's rows as shown, top to bottom. */
  rows(): Promise<Array<SubscriptionRow & { readonly id: string }>> {
    return this.settings.rows<SubscriptionRow>('subscriptions-rows', 'subscription');
  }
}
