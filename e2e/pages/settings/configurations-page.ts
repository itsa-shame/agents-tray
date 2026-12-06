import type { TrayClient } from '../../services/clients';
import type { Locator } from '../../services/engine/locator';
import type { AgentChoice } from './installations-page';
import { SettingsWindow } from './settings-window';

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
 * the toolbar, the selected configuration's editor (variables `env:<name>`), the subscriptions' own choices
 * (`subscription-config:<id>` → `choice`) and what the tray sets itself.
 */
export class ConfigurationsPage {
  readonly settings: SettingsWindow;
  readonly agent: Locator;
  readonly newConfig: Locator;
  readonly remove: Locator;
  readonly copy: Locator;
  readonly help: Locator;
  readonly trayVariables: Locator;
  readonly addVariable: Locator;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    const id = (name: string): Locator => this.settings.byId(name);
    this.agent = id('configurations-agent');
    this.newConfig = id('configurations-new');
    this.remove = id('configurations-remove');
    this.copy = id('configurations-copy');
    this.help = id('configurations-help');
    this.trayVariables = id('configurations-tray-variables');
    this.addVariable = id('config-add-variable');
  }

  get ok(): Locator { return this.settings.ok; }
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

  /** A subscription's row under the table. */
  subscription(subscription: string): Locator {
    return this.settings.byId(`subscription-config:${subscription}`);
  }

  /** A subscription's own choice of configuration (a select). */
  subscriptionChoice(subscription: string): Locator {
    return this.subscription(subscription).byId('choice');
  }

  /** A variable's value box in the selected configuration's editor. */
  variable(name: string): Locator {
    return this.settings.byId(`env:${name}`).byId('value');
  }

  /** Makes a configuration the agent's default in the settings' draft (OK saves it). */
  async draftDefault(agent: AgentChoice, configId: string): Promise<void> {
    await this.chooseAgent(agent);
    await this.config(configId).byId('default').click();
    await this.config(configId).waitFor({ match: { 'model.IsDefault': true } });
  }
}
