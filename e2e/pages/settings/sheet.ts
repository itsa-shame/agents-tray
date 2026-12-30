import type { AppWindow, Locator } from '../../services/engine/locator';

/** A sheet's name in ids: its card is `<name>-sheet` (docs/testing/harness/ui-ids.md). */
export type SheetName = 'memory-import' | 'config' | 'sync' | 'toolkit-merge' | 'toolkit-history' | 'toolkit-clear' |
  'subscription' | 'token' | 'install' | 'switch' | 'uninstall' | 'update' | 'patterns';

/**
 * A sheet over the settings window (docs/settings-sheets/PLAN.md): its card, the title, the path of steps
 * (`sheet-step:<Step>`), Back, Next (`sheet-next`; a step's own action keeps the id of the page button it replaced),
 * Cancel / Close and the busy line. One sheet is open at a time.
 */
export class Sheet {
  readonly title: Locator;
  readonly steps: Locator;
  readonly back: Locator;
  readonly next: Locator;
  readonly close: Locator;
  readonly busy: Locator;

  constructor(private readonly window: AppWindow) {
    this.title = window.byId('sheet-title');
    this.steps = window.byId('sheet-steps');
    this.back = window.byId('sheet-back');
    this.next = window.byId('sheet-next');
    this.close = window.byId('sheet-close');
    this.busy = window.byId('sheet-busy');
  }

  card(name: SheetName): Locator {
    return this.window.byId(`${name}-sheet`);
  }

  /** A step on the path (`isCurrent`, `isDone` in its model). */
  step(key: string): Locator {
    return this.window.byId(`sheet-step:${key}`);
  }

  async waitOpen(name: SheetName): Promise<void> {
    await this.card(name).waitFor({ state: 'visible' });
  }

  async waitClosed(name: SheetName): Promise<void> {
    await this.card(name).waitFor({ state: 'hidden' });
  }

  /** Cancel or Close, then the sheet is gone. */
  async dismiss(name: SheetName): Promise<void> {
    await this.close.click();
    await this.waitClosed(name);
  }

  /** Next until the step is current (Next must be enabled on each step on the way). */
  async nextTo(key: string, steps = 4): Promise<void> {
    for (let index = 0; index < steps; index++) {
      if ((await this.step(key).query())?.model?.IsCurrent === true) return;
      await this.next.waitFor({ state: 'enabled' });
      await this.next.click();
    }
    await this.step(key).waitFor({ match: { 'model.IsCurrent': true } });
  }
}
