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

/** Claude's form under the table: a subscription from a setup token. */
export class ClaudeForm {
  readonly name: Locator;
  readonly token: Locator;
  readonly getToken: Locator;
  readonly error: Locator;
  readonly confirm: Locator;

  constructor(window: AppWindow) {
    this.name = window.byId('claude-form-name');
    this.token = window.byId('claude-form-token');
    this.getToken = window.byId('claude-form-get-token');
    this.error = window.byId('claude-form-error');
    this.confirm = window.byId('claude-form-confirm');
  }

  async add(name: string, token: string): Promise<void> {
    await this.name.fill(name);
    await this.token.fill(token);
    await this.confirm.click();
  }
}

/** What a Codex or Antigravity subscription's folder starts with (`seed:<key>`). */
export type SeedItem = 'codex-config' | 'codex-instructions' | 'codex-skills' | 'codex-prompts' | 'agy-settings' |
  'agy-mcp' | (string & {});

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
  readonly help: Locator;
  readonly claudeForm: ClaudeForm;
  readonly folderForm: FolderForm;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    const window = this.settings.window;
    this.machine = window.byId('subscriptions-machine');
    this.machineNote = window.byId('subscriptions-machine-note');
    this.agent = window.byId('subscriptions-agent');
    this.add = window.byId('subscriptions-add');
    this.remove = window.byId('subscriptions-remove');
    this.rename = window.byId('subscriptions-rename');
    this.help = window.byId('subscriptions-help');
    this.claudeForm = new ClaudeForm(window);
    this.folderForm = new FolderForm(window);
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
