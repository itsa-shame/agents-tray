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
  }

  /**
   * The check box of one agent's notes of one type for one project (`isChecked`; its text counts the notes and the
   * new ones). Notes that are about no project have the store's `_global`.
   */
  importRow(agent: 'claude' | 'codex' | 'antigravity', project: string, type: string): Locator {
    return this.window.byId(`memory-import:${agent}:${project}:${type}`);
  }
}
