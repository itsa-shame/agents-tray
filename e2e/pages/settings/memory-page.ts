import type { AppWindow, Locator } from '../../services/engine/locator';

/**
 * Settings › Agents › Memory (docs/shared-memory/PLAN.md): the shared memory's switch (`isChecked`), what keeps its
 * store from running with Try again, and the store's facts; while the store runs, the import of Claude Code's own
 * notes (a check box per project and type).
 */
export class MemoryPage {
  readonly importFind: Locator;
  readonly importNone: Locator;
  readonly importError: Locator;
  readonly importDone: Locator;
  readonly importRun: Locator;
  readonly enable: Locator;
  readonly error: Locator;
  readonly retry: Locator;
  readonly state: Locator;
  readonly version: Locator;
  readonly program: Locator;
  readonly data: Locator;
  readonly address: Locator;

  constructor(private readonly window: AppWindow) {
    this.importFind = window.byId('memory-import-find');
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
  }

  /** The check box of one project's notes of one type (`isChecked`; its text counts the notes and the new ones). */
  importRow(project: string, type: string): Locator {
    return this.window.byId(`memory-import:${project}:${type}`);
  }
}
