import type { TrayClient } from '../../services/clients';
import type { Locator } from '../../services/engine/locator';
import { SettingsWindow } from './settings-window';

/** An app's row on the Method page (LaunchMethodRow). */
export interface MethodRow {
  readonly Name: string;
  readonly Detail: string;
  readonly IsDefault: boolean;
  readonly HelperText: string;
  readonly ShowInstall: boolean;
  readonly Note: string;
}

/**
 * Settings › Launch › Method: the apps found (`method:<code>` with `choose`, `install-plugin`, `plugin-state`,
 * `plugin-note`), the blocked-save line (`method-blocked`), the subscriptions' own methods
 * (`subscription-method:<agent>:<id>` → `choice`).
 */
export class MethodPage {
  readonly settings: SettingsWindow;
  readonly blocked: Locator;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    this.blocked = this.settings.byId('method-blocked');
  }

  get ok(): Locator { return this.settings.ok; }
  get apply(): Locator { return this.settings.apply; }

  /** Opens the settings from the tray menu on Launch › Method. */
  async open(): Promise<this> {
    await this.settings.open('Method');
    return this;
  }

  /** An app's row by its code (`windows-terminal`, `vscode`…). */
  app(code: string): Locator {
    return this.settings.byId(`method:${code}`);
  }

  /** The apps as shown, top to bottom. */
  rows(): Promise<Array<MethodRow & { readonly id: string }>> {
    return this.settings.rows<MethodRow>('method-apps', 'method');
  }

  /** Makes an app the default in the draft (OK saves it). */
  async chooseDefault(code: string): Promise<void> {
    await this.app(code).byId('choose').click();
    await this.app(code).waitFor({ match: { 'model.IsDefault': true } });
  }

  /** A subscription's own method (a select): `<agent>:<id>`, e.g. `claude:main`. */
  subscriptionChoice(key: string): Locator {
    return this.settings.byId(`subscription-method:${key}`).byId('choice');
  }
}
