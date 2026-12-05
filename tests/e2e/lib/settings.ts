import type { TrayApp } from './app';
import type { AppWindow, ElementProps, Locator } from './locator';

/** A page of the settings tree (SettingsPageId). */
export type SettingsPage = 'Appearance' | 'Language' | 'Tiles' | 'System' | 'Agents' | 'Subscriptions' | 'Versions' |
  'Configurations' | 'Launch' | 'Folders' | 'Terminal' | 'TerminalApp' | 'History' | 'Shortcuts';

/** The settings window: open it from the tray menu on a page; OK, Apply, Cancel; rows of a table by their ids. */
export class Settings {
  readonly ok: Locator;
  readonly apply: Locator;
  readonly cancel: Locator;

  private constructor(readonly window: AppWindow) {
    this.ok = window.byId('settings-ok');
    this.apply = window.byId('settings-apply');
    this.cancel = window.byId('settings-cancel');
  }

  static async open(app: TrayApp, page: SettingsPage): Promise<Settings> {
    await app.tray.menu();
    await app.tray.invoke(['Settings…']);
    const window = await app.waitForWindow('settings');
    await window.byId(`settings-nav:${page}`).click();
    return new Settings(window);
  }

  /** The settings window the app opened itself (the card's "+" opens a subscription form in it). */
  static attach(window: AppWindow): Settings {
    return new Settings(window);
  }

  byId(id: string): Locator {
    return this.window.byId(id);
  }

  /** The shown rows a table's container holds (`<container>` → `<prefix>:*`), top to bottom. */
  async rows<T>(container: string, prefix: string): Promise<Array<T & { readonly id: string }>> {
    const rows = await this.window.byId(container).byId(`${prefix}:*`).queryAll();
    return rows.filter((row) => row.visible)
      .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map((row: ElementProps) => ({ ...(row.model as T), id: row.id ?? '' }));
  }
}
