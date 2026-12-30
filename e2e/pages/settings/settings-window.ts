import type { TrayClient } from '../../services/clients';
import type { WindowInfo } from '../../services/engine/protocol';
import type { AppWindow, ElementProps, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';
import { FoldersPage, HistoryFoldersPage, LanguagePage, ShortcutsPage, TilesPage } from './general-pages';
import { MemoryPage } from './memory-page';
import { ToolkitPage } from './toolkit-page';
import { Sheet } from './sheet';

/** A page of the settings tree (SettingsPageId). */
export type SettingsPageId = 'Appearance' | 'Language' | 'Tiles' | 'System' | 'Agents' | 'Subscriptions' | 'Versions' |
  'Configurations' | 'Telemetry' | 'Memory' | 'Toolkit' | 'Mcp' | 'Machines' | 'FolderSync' | 'Mutagen' | 'Launch' | 'Method' | 'Folders' | 'Terminal' | 'TerminalApp' | 'History' | 'Shortcuts';

/** A row of the settings tree as shown (`settings-nav:<page>`). */
export interface NavRow {
  readonly page: string;
  readonly title: string;
  readonly depth: number;
  readonly selected: boolean;
}

const CLOSE_TIMEOUT_MS = 10_000;

/**
 * The settings window: opened from the tray menu on a page; the tree, the search and the breadcrumbs; OK, Apply,
 * Cancel; the pages with a few controls each (`language`, `tiles`, `folders`, `historyFolders`, `shortcuts`). The pages
 * with tables have page objects of their own (InstallationsPage, ConfigurationsPage, SubscriptionsPage).
 */
export class SettingsWindow {
  readonly window: AppWindow;
  readonly ok: Locator;
  readonly apply: Locator;
  readonly cancel: Locator;
  readonly search: Locator;
  readonly crumbSection: Locator;
  readonly crumbPage: Locator;
  readonly language: LanguagePage;
  readonly tiles: TilesPage;
  readonly folders: FoldersPage;
  readonly historyFolders: HistoryFoldersPage;
  readonly shortcuts: ShortcutsPage;
  readonly memory: MemoryPage;
  readonly toolkit: ToolkitPage;
  /** The sheet over the window, while one is open. */
  readonly sheet: Sheet;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('settings');
    this.ok = this.window.byId('settings-ok');
    this.apply = this.window.byId('settings-apply');
    this.cancel = this.window.byId('settings-cancel');
    this.search = this.window.byId('settings-search');
    this.crumbSection = this.window.byId('settings-crumb-section');
    this.crumbPage = this.window.byId('settings-crumb-page');
    this.language = new LanguagePage(this.window);
    this.tiles = new TilesPage(this.window);
    this.folders = new FoldersPage(this.window);
    this.historyFolders = new HistoryFoldersPage(this.window);
    this.shortcuts = new ShortcutsPage(this.window);
    this.memory = new MemoryPage(this.window);
    this.toolkit = new ToolkitPage(this.window);
    this.sheet = new Sheet(this.window);
  }

  /** Settings… in the tray menu, then the page in the tree (none: the page the window opens on). */
  async open(page?: SettingsPageId): Promise<this> {
    await this.app.tray.menu();
    await this.app.tray.invoke(['Settings…']);
    await this.app.waitForWindow('settings');
    if (page) await this.goTo(page);
    return this;
  }

  /** The settings window the app opened itself (the card's "+" opens a subscription form in it). */
  async attach(): Promise<this> {
    await this.app.waitForWindow('settings');
    return this;
  }

  info(): Promise<WindowInfo | undefined> {
    return this.app.windowInfo('settings');
  }

  /** A page's row in the tree. */
  nav(page: SettingsPageId | string): Locator {
    return this.window.byId(`settings-nav:${page}`);
  }

  async goTo(page: SettingsPageId | string): Promise<void> {
    await this.nav(page).click();
  }

  byId(id: string): Locator {
    return this.window.byId(id);
  }

  /** How many pixels of the open page lie outside the window until it is scrolled; 0 when all of it is in sight. */
  async hiddenHeight(): Promise<number> {
    const hidden = (await this.info())?.hiddenHeight;
    if (hidden === undefined) throw new Error('The settings window is not open.');
    return hidden;
  }

  /** Waits until the window is gone (after OK or Cancel). */
  async waitClosed(timeoutMs = CLOSE_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.app.windowNames()).includes('settings') ? undefined : true, {
      timeoutMs,
      message: () => `The settings window was still open after ${timeoutMs} ms.`,
    });
  }

  /** The tree's rows as shown, top to bottom. */
  async treeRows(): Promise<NavRow[]> {
    const rows = await this.window.byId('settings-nav:*').queryAll();
    return byTop(rows).map((row) => ({
      page: (row.id ?? '').replace('settings-nav:', ''),
      title: row.model?.Title as string,
      depth: row.model?.Depth as number,
      selected: row.model?.IsSelected as boolean,
    }));
  }

  /** The shown rows a table's container holds (`<container>` → `<prefix>:*`), top to bottom, with their ids. */
  async rows<T>(container: string, prefix: string): Promise<Array<T & { readonly id: string }>> {
    const rows = await this.window.byId(container).byId(`${prefix}:*`).queryAll();
    return byTop(rows).map((row) => ({ ...(row.model as T), id: row.id ?? '' }));
  }
}

/** The shown controls, top to bottom. */
export function byTop(controls: readonly ElementProps[]): ElementProps[] {
  return controls.filter((control) => control.visible).sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0));
}

/** A select's options (value and text), none when it is not found. */
export function selectOptions(props: ElementProps | null): SelectOption[] {
  return (props?.options as SelectOption[] | undefined) ?? [];
}

export interface SelectOption {
  readonly value: string;
  readonly text: string;
}
