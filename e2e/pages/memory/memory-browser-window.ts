import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';

/**
 * The memory browser (docs/memory-browser/PLAN.md), opened by "Browse the memory…" on the Memory page: the search, the
 * filters and the order, the pages (`memory-page:<project>/<path>`) and the open page with its facts and text.
 */
export class MemoryBrowserWindow {
  readonly window: AppWindow;
  readonly search: Locator;
  readonly refresh: Locator;
  readonly project: Locator;
  readonly writer: Locator;
  readonly sort: Locator;
  /** The box that lists the store's own reports too. */
  readonly upkeep: Locator;
  readonly count: Locator;
  readonly empty: Locator;
  readonly title: Locator;
  readonly added: Locator;
  /** The page as Markdown (shown first) and as it is written. */
  readonly markdown: Locator;
  readonly body: Locator;
  readonly mode: Locator;
  readonly edit: Locator;
  readonly editor: Locator;
  readonly save: Locator;
  readonly saveOver: Locator;
  readonly cancel: Locator;
  readonly error: Locator;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('memory-browser');
    this.search = this.window.byId('memory-browser-search');
    this.refresh = this.window.byId('memory-browser-refresh');
    this.project = this.window.byId('memory-browser-project');
    this.writer = this.window.byId('memory-browser-writer');
    this.sort = this.window.byId('memory-browser-sort');
    this.upkeep = this.window.byId('memory-browser-upkeep');
    this.count = this.window.byId('memory-browser-count');
    this.empty = this.window.byId('memory-browser-empty');
    this.title = this.window.byId('memory-page-title');
    this.added = this.window.byId('memory-page-added');
    this.markdown = this.window.byId('memory-page-markdown');
    this.body = this.window.byId('memory-page-body');
    this.mode = this.window.byId('memory-page-mode');
    this.edit = this.window.byId('memory-page-edit');
    this.editor = this.window.byId('memory-page-editor');
    this.save = this.window.byId('memory-page-save');
    this.saveOver = this.window.byId('memory-page-save-over');
    this.cancel = this.window.byId('memory-page-cancel');
    this.error = this.window.byId('memory-page-error');
  }

  async waitOpen(): Promise<this> {
    await this.app.waitForWindow('memory-browser');
    return this;
  }

  row(project: string, page: string): Locator {
    return this.window.byId(`memory-page:${project}/${page}`);
  }

  /** The ids of the pages listed, top to bottom. */
  async rows(): Promise<string[]> {
    const rows = await this.window.byId('memory-page:*').queryAll();
    // A row the list keeps for reuse is still in the tree, far outside the window.
    return rows.filter((row) => row.visible && (row.bounds?.x ?? -1) >= 0)
      .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map((row) => row.id ?? '');
  }
}
