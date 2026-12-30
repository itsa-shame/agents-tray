import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { SettingsWindow } from './settings-window';

/** What a token is made with; what is left out stays as the sheet offers it (opening sessions, no subscription). */
export interface TokenForm {
  readonly name: string;
  readonly open?: boolean;
  readonly send?: boolean;
  readonly headless?: boolean;
  /** The skill that tells the agents when and how to use the server; a new token has it ticked. */
  readonly skill?: boolean;
  /** The ids of the subscriptions that get it. */
  readonly subscriptions?: readonly string[];
}

/** A token's sheet (`token`): its name, what an agent with it may do, the skill, the subscriptions that have it. */
export class TokenSheet {
  readonly name: Locator;
  readonly open: Locator;
  readonly send: Locator;
  readonly headless: Locator;
  readonly skill: Locator;
  readonly problem: Locator;
  readonly done: Locator;

  constructor(private readonly window: AppWindow) {
    this.name = window.byId('token-name');
    this.open = window.byId('token-open');
    this.send = window.byId('token-send');
    this.headless = window.byId('token-headless');
    this.skill = window.byId('token-skill');
    this.problem = window.byId('token-problem');
    this.done = window.byId('token-done');
  }

  subscription(id: string): Locator {
    return this.window.byId(`token-subscription:${id}`);
  }

  /** Fills the sheet as a person does and keeps the token (a draft until Apply or OK). */
  async fill(form: TokenForm): Promise<void> {
    await this.name.waitFor({ state: 'visible' });
    await this.name.fill(form.name);
    await tick(this.open, form.open ?? true);
    if (form.open ?? true) await tick(this.send, form.send ?? false);
    await tick(this.headless, form.headless ?? false);
    if (form.skill !== undefined) await tick(this.skill, form.skill);
    for (const id of form.subscriptions ?? []) await tick(this.subscription(id), true);
    await this.done.click();
    await this.name.waitFor({ state: 'hidden' });
  }
}

/** Settings › Agents › MCP server: the tokens that say what agents may do with other agents. */
export class McpPage {
  readonly settings: SettingsWindow;
  readonly sheet: TokenSheet;
  readonly add: Locator;
  readonly remove: Locator;
  readonly edit: Locator;
  readonly copy: Locator;
  readonly copyEntry: Locator;
  readonly note: Locator;
  readonly empty: Locator;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    this.sheet = new TokenSheet(this.settings.window);
    this.add = this.settings.byId('tokens-add');
    this.remove = this.settings.byId('tokens-remove');
    this.edit = this.settings.byId('tokens-edit');
    this.copy = this.settings.byId('tokens-copy');
    this.copyEntry = this.settings.byId('tokens-copy-entry');
    this.note = this.settings.byId('tokens-note');
    this.empty = this.settings.byId('tokens-empty');
  }

  get ok(): Locator { return this.settings.ok; }

  row(name: string): Locator {
    return this.settings.byId(`token:${name}`);
  }

  /** Opens the settings from the tray menu on Agents › MCP server. */
  async open(): Promise<this> {
    await this.settings.open('Mcp');
    return this;
  }

  /** "+", the sheet filled, Add. */
  async addToken(form: TokenForm): Promise<void> {
    await this.add.click();
    await this.sheet.fill(form);
    await this.row(form.name).waitFor({ state: 'visible' });
  }

  async select(name: string): Promise<void> {
    await this.row(name).click();
    await this.remove.waitFor({ state: 'enabled' });
  }
}

async function tick(box: Locator, on: boolean): Promise<void> {
  const shown = await box.waitFor({ state: 'visible' });
  if ((shown?.isChecked ?? false) !== on) await box.click();
}
