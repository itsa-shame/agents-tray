import type { TrayClient } from '../../services/clients';
import type { WindowInfo } from '../../services/engine/protocol';
import type { AppWindow, Locator } from '../../services/engine/locator';

/**
 * The session history ("Search sessions"): the query, the tabs (`history-tab:all`, `history-tab:<folder>`), the
 * loading line and the rows (`recent:<session>`, with `open` and `pin`).
 */
export class HistoryWindow {
  readonly window: AppWindow;
  readonly search: Locator;
  readonly loading: Locator;
  readonly results: Locator;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('history');
    this.search = this.window.byId('history-search');
    this.loading = this.window.byId('history-loading');
    this.results = this.window.byId('history-results');
  }

  /** Waits for the window the app opened (the card's History button, the shortcut). */
  async waitOpen(): Promise<this> {
    await this.app.waitForWindow('history');
    return this;
  }

  info(): Promise<WindowInfo | undefined> {
    return this.app.windowInfo('history');
  }

  row(sessionId: string): Locator {
    return this.window.byId(`recent:${sessionId}`);
  }

  /** The ids of the tabs shown, left to right (`history-tab:all` first). */
  async tabs(): Promise<string[]> {
    const tabs = await this.window.byId('history-tab:*').queryAll();
    return tabs.filter((tab) => tab.visible)
      .sort((a, b) => (a.bounds?.x ?? 0) - (b.bounds?.x ?? 0))
      .map((tab) => tab.id ?? '');
  }
}
