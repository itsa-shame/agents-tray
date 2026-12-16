import type { AppWindow, Locator } from '../../services/engine/locator';

/**
 * Settings › Agents › Memory (docs/shared-memory/PLAN.md): the shared memory's switch (`isChecked`), what keeps its
 * store from running with Try again, and the store's facts.
 */
export class MemoryPage {
  readonly enable: Locator;
  readonly error: Locator;
  readonly retry: Locator;
  readonly state: Locator;
  readonly version: Locator;
  readonly program: Locator;
  readonly data: Locator;
  readonly address: Locator;

  constructor(window: AppWindow) {
    this.enable = window.byId('memory-enable');
    this.error = window.byId('memory-error');
    this.retry = window.byId('memory-retry');
    this.state = window.byId('memory-state');
    this.version = window.byId('memory-version');
    this.program = window.byId('memory-program');
    this.data = window.byId('memory-data');
    this.address = window.byId('memory-address');
  }
}
