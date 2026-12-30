import type { TrayClient } from '../../services/clients';
import type { Locator } from '../../services/engine/locator';
import type { AgentChoice } from './installations-page';
import { SettingsWindow } from './settings-window';
import type { Sheet } from './sheet';

/** A row of the configurations table (LaunchConfigRow). */
export interface ConfigRow {
  readonly Id: string | null;
  readonly Key: string;
  readonly Name: string;
  readonly Arguments: string;
  readonly IsDefault: boolean;
  readonly IsSelected: boolean;
}

/**
 * Settings › Agents › Configurations: the agent select, the table (`config:<id>`, `config:none` for No configuration),
 * the toolbar ("+", −, ⧉, ✎), the subscription select (`configurations-scope`), whose choice the radio marks; a configuration
 * is edited in its sheet (docs/settings-sheets/PLAN.md): Start (`config-start:<empty | preset id>`, the name),
 * Flags, Variables (`env:<name>`), Check (the command line, what the tray sets itself), then `config-done`.
 */
export class ConfigurationsPage {
  readonly settings: SettingsWindow;
  readonly agent: Locator;
  /** "+": a new configuration's sheet. */
  readonly add: Locator;
  readonly remove: Locator;
  readonly copy: Locator;
  /** ✎: the selected configuration's sheet. */
  readonly edit: Locator;
  readonly help: Locator;
  /** On the sheet's Check step. */
  readonly trayVariables: Locator;
  /** On the sheet's Variables step. */
  readonly addVariable: Locator;
  /** The sheet's Add / Done on its Check step. */
  readonly done: Locator;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    const id = (name: string): Locator => this.settings.byId(name);
    this.agent = id('configurations-agent');
    this.add = id('configurations-add');
    this.remove = id('configurations-remove');
    this.copy = id('configurations-copy');
    this.edit = id('configurations-edit');
    this.done = id('config-done');
    this.help = id('configurations-help');
    this.trayVariables = id('configurations-tray-variables');
    this.addVariable = id('config-add-variable');
  }

  get ok(): Locator { return this.settings.ok; }
  get sheet(): Sheet { return this.settings.sheet; }
  get apply(): Locator { return this.settings.apply; }

  /** Opens the settings from the tray menu on Agents › Configurations. */
  async open(): Promise<this> {
    await this.settings.open('Configurations');
    return this;
  }

  async chooseAgent(agent: AgentChoice): Promise<void> {
    await this.agent.select(agent);
  }

  /** A configuration's row (`none`, a preset's id such as `plan`, or a copy's key). */
  config(id: string): Locator {
    return this.settings.byId(`config:${id}`);
  }

  /** The table's rows as shown, top to bottom. */
  rows(): Promise<Array<ConfigRow & { readonly id: string }>> {
    return this.settings.rows<ConfigRow>('configurations-rows', 'config');
  }

  /** A row `rows()` returned, by the id the engine gave it (a copy's key is known only once it is made). */
  rowOf(row: { readonly id: string }): Locator {
    return this.settings.byId(row.id);
  }

  /** The subscription select: '' for all of them (the agent's default), else a subscription's id. */
  get scope(): Locator {
    return this.settings.byId('configurations-scope');
  }

  /** The table for one subscription (its own choice) or, with '', for all of them. */
  async chooseScope(subscription: string): Promise<void> {
    await this.scope.select(subscription);
    await this.config('inherit').waitFor({ state: subscription ? 'visible' : 'detached' });
  }

  /** A variable's value box in the selected configuration's editor. */
  variable(name: string): Locator {
    return this.settings.byId(`env:${name}`).byId('value');
  }

  /** "+", then the start in the sheet: `empty` or a preset's id. */
  async newFrom(start: string): Promise<void> {
    await this.add.click();
    await this.sheet.waitOpen('config');
    await this.settings.byId(`config-start:${start}`).click();
    await this.settings.byId(`config-start:${start}`).waitFor({ match: { isChecked: true } });
  }

  /** The sheet's Add / Done on its Check step; the sheet goes and the draft keeps the configuration. */
  async finish(): Promise<void> {
    await this.sheet.nextTo('Check');
    await this.done.click();
    await this.sheet.waitClosed('config');
  }

  /** Makes a configuration the agent's default in the settings' draft (OK saves it). */
  async draftDefault(agent: AgentChoice, configId: string): Promise<void> {
    await this.chooseAgent(agent);
    await this.config(configId).byId('default').click();
    await this.config(configId).waitFor({ match: { 'model.IsDefault': true } });
  }
}
