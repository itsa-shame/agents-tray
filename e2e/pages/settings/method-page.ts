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
 * Settings › Launch › Method: the subscription select on top (`method-scope`: "" for all subscriptions, else
 * `<agent>:<id>`), the apps found for that scope (`method:<code>` with `choose`, `install-plugin`, `plugin-state`;
 * in a subscription's scope `method:default` first, which follows the default), the install notes
 * (`plugin-note`) and the blocked-save line (`method-blocked`).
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

  /** The subscription select on top of the page. */
  get scope(): Locator {
    return this.settings.byId('method-scope');
  }

  /** Shows a subscription's method (`<agent>:<id>`, e.g. `claude:main`), or the default with "". */
  async chooseScope(key: string): Promise<void> {
    await this.scope.waitFor({ state: 'visible' });
    await this.scope.select(key);
    await this.scope.waitFor({ match: { selectedValue: key } });
  }

  /**
   * Checks a row in the shown scope, in the draft (OK saves it): an app's code, or `default` in a subscription's
   * scope to follow the default again.
   */
  async choose(code: string): Promise<void> {
    await this.app(code).byId('choose').click();
    await this.app(code).waitFor({ match: { 'model.IsDefault': true } });
  }
}
