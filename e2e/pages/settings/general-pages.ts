import type { AppWindow, Locator } from '../../services/engine/locator';

/** Settings › Language. */
export class LanguagePage {
  readonly select: Locator;

  constructor(window: AppWindow) {
    this.select = window.byId('settings-language');
  }
}

/** How the card shows the subscriptions (TileMode): `auto` (by their number), `Row`, `TwoRows` (icons), `List`. */
export type TileView = 'auto' | 'Row' | 'TwoRows' | 'List';

/** Settings › Tiles. */
export class TilesPage {
  /** The select: a view, or `auto`. */
  readonly view: Locator;

  constructor(window: AppWindow) {
    this.view = window.byId('tiles-view');
  }

  async choose(view: TileView): Promise<void> {
    await this.view.waitFor({ state: 'visible' });
    await this.view.select(view);
  }
}

/** Settings › Folders: the last used folder, Always this folder (its `detail` is the folder), Choose…. */
export class FoldersPage {
  readonly last: Locator;
  readonly pinned: Locator;
  readonly choose: Locator;

  constructor(window: AppWindow) {
    this.last = window.byId('folders-last');
    this.pinned = window.byId('folders-pinned');
    this.choose = window.byId('folders-choose');
  }
}

/** Settings › Session history: a folder's row (`model`: Folder, IsPinned, IsShown) with its cells `pinned`, `shown`. */
export class HistoryFoldersPage {
  constructor(private readonly window: AppWindow) {}

  folder(folder: string): Locator {
    return this.window.byId(`history-folder:${folder}`);
  }
}

/** A global shortcut's action as its row names it (HotkeyAction). */
export type ShortcutAction = 'ToggleCard' | 'NewAgent' | 'History';

/** Settings › Keyboard shortcuts (Windows): an action's row (`model`: Title, Keys, IsSet, IsRecording). */
export class ShortcutsPage {
  readonly filter: Locator;

  constructor(private readonly window: AppWindow) {
    this.filter = window.byId('shortcuts-filter');
  }

  shortcut(action: ShortcutAction): Locator {
    return this.window.byId(`shortcut:${action}`);
  }
}
