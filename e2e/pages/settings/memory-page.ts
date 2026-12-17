import type { AppWindow, Locator } from '../../services/engine/locator';
import { Sheet } from './sheet';

/**
 * Settings › Agents › Memory (docs/shared-memory/PLAN.md): the shared memory's switch (`isChecked`), what keeps its
 * store from running with Try again, and the store's facts; while the store runs, "Scan for built-in memories…", which
 * opens the import's sheet (docs/settings-sheets/PLAN.md): Find as it opens, Choose with a check box per agent, project
 * and type, Import with what was written.
 */
export class MemoryPage {
  /** "Scan for built-in memories…": opens the import's sheet, which reads the folders at once. */
  readonly importFind: Locator;
  readonly importNone: Locator;
  readonly importError: Locator;
  readonly importDone: Locator;
  /** The sheet's Import on its Choose step. */
  readonly importRun: Locator;
  readonly enable: Locator;
  readonly error: Locator;
  readonly retry: Locator;
  readonly state: Locator;
  readonly version: Locator;
  readonly program: Locator;
  readonly data: Locator;
  readonly address: Locator;
  /** Clean all: asks first, then removes everything the store holds. */
  readonly clean: Locator;
  /** The line after a clean. */
  readonly cleaned: Locator;
  /** The words the import's rows must hold to be shown. */
  readonly importFilter: Locator;
  /** Ticks the rows shown; reads Clear selection once they all are. */
  readonly importSelectAll: Locator;
  /** "Ticked: 2 of 9". */
  readonly importTicked: Locator;
  readonly sheet: Sheet;

  constructor(private readonly window: AppWindow) {
    this.clean = window.byId('memory-clean');
    this.cleaned = window.byId('memory-cleaned');
    this.importFind = window.byId('memory-import-find');
    this.importFilter = window.byId('memory-import-filter');
    this.importSelectAll = window.byId('memory-import-select-all');
    this.importTicked = window.byId('memory-import-ticked');
    this.importNone = window.byId('memory-import-none');
    this.importError = window.byId('memory-import-error');
    this.importDone = window.byId('memory-import-done');
    this.importRun = window.byId('memory-import-run');
    this.enable = window.byId('memory-enable');
    this.error = window.byId('memory-error');
    this.retry = window.byId('memory-retry');
    this.state = window.byId('memory-state');
    this.version = window.byId('memory-version');
    this.program = window.byId('memory-program');
    this.data = window.byId('memory-data');
    this.address = window.byId('memory-address');
    this.sheet = new Sheet(window);
  }

  /**
   * The check box of one agent's notes of one type for one project (`isChecked`; its text counts the notes and the
   * new ones), on the sheet's Choose step. Notes that are about no project have the store's `_global`.
   */
  importRow(agent: 'claude' | 'codex' | 'antigravity', project: string, type: string): Locator {
    return this.window.byId(`memory-import:${agent}:${project}:${type}`);
  }

  /** After an import: Back to Choose, with the counts read again. */
  async backToChoose(): Promise<void> {
    await this.sheet.back.click();
    await this.sheet.step('Choose').waitFor({ match: { 'model.IsCurrent': true } });
  }

  /** Close: the sheet goes and the page is usable again. */
  async closeImport(): Promise<void> {
    await this.sheet.dismiss('memory-import');
  }
}
