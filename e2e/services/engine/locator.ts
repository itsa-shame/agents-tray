import type { EngineClient } from './engine-client';

/** A control's properties as the engine reports them (ElementProps in AgentsToolkit.TestEngine). */
export interface ElementProps {
  readonly type: string;
  readonly id?: string;
  readonly path: string;
  readonly window?: string;
  readonly visible: boolean;
  readonly enabled: boolean;
  readonly text?: string;
  readonly texts?: readonly string[];
  readonly bounds?: { x: number; y: number; width: number; height: number };
  /** The plain values of the item an identified control shows (ModelProps): `Row.Title`, `Row.Working`… */
  readonly model?: Readonly<Record<string, unknown>>;
  readonly [state: string]: unknown;
}

/** `actionable`: shown and enabled, what a click, fill, toggle or select waits for first. */
export type WaitState = 'attached' | 'detached' | 'visible' | 'hidden' | 'enabled' | 'disabled' | 'actionable';

/** How long an action waits for its control to become actionable, as Playwright's actions do. */
const ACTION_TIMEOUT_MS = 10_000;

export interface WaitOptions {
  readonly state?: WaitState;
  readonly text?: string;
  readonly contains?: string;
  /** Property values to wait for, by path: `{ 'model.Row.Working': true }`. */
  readonly match?: Readonly<Record<string, string | number | boolean | null>>;
  readonly timeoutMs?: number;
}

/** The engine's locator: AutomationIds from a window down (UiTarget). */
export interface Target {
  readonly window?: string;
  readonly path: readonly string[];
}

/**
 * A control found by its AutomationId path, acted on through the engine. Like Playwright's locators it is lazy: the
 * control is looked up again on every call.
 */
export class Locator {
  constructor(private readonly client: EngineClient, readonly target: Target) {}

  /** A control inside this one. */
  byId(id: string): Locator {
    return new Locator(this.client, { window: this.target.window, path: [...this.target.path, id] });
  }

  /** Each action first waits until its control is shown and enabled (`actionable`), as Playwright's do. */
  async click(options: { button?: 'primary' | 'secondary'; taps?: 1 | 2 } = {}): Promise<ElementProps> {
    await this.actionable();
    return this.client.call('click', { target: this.target, ...options });
  }

  /** The pointer over the control (`leave`: away from it): a hovered session row shows its buttons. */
  async hover(options: { leave?: boolean } = {}): Promise<ElementProps> {
    await this.actionable();
    return this.client.call('hover', { target: this.target, ...options });
  }

  async fill(text: string, options: { submit?: boolean } = {}): Promise<ElementProps> {
    await this.actionable();
    return this.client.call('fill', { target: this.target, text, ...options });
  }

  async toggle(value?: boolean): Promise<ElementProps> {
    await this.actionable();
    return this.client.call('toggle', { target: this.target, value });
  }

  /** Picks an option by its value (a select drawn by the app: opens it and taps the option's row). */
  async select(value: string): Promise<ElementProps> {
    await this.actionable();
    return this.client.call('select', { target: this.target, value });
  }

  private async actionable(): Promise<void> {
    await this.waitFor({ state: 'actionable', timeoutMs: ACTION_TIMEOUT_MS });
  }

  /** The control's properties, or null when nothing matches. */
  query(): Promise<ElementProps | null> {
    return this.client.call('query', { target: this.target });
  }

  /** Every control the path reaches (an id ending in `*` matches every id it starts: `install:*`). */
  queryAll(): Promise<ElementProps[]> {
    return this.client.call('queryAll', { target: this.target });
  }

  waitFor(options: WaitOptions = {}): Promise<ElementProps | null> {
    const timeoutMs = options.timeoutMs ?? 10_000;
    return this.client.call('waitFor', { target: this.target, ...options, timeoutMs }, timeoutMs + 5_000);
  }

  screenshot(name: string): Promise<{ path: string }> {
    return this.client.call('screenshot', { target: this.target, name });
  }
}

/** One of the app's windows (card, history, settings): locators inside it. */
export class AppWindow {
  constructor(private readonly client: EngineClient, readonly name: string) {}

  byId(id: string): Locator {
    return new Locator(this.client, { window: this.name, path: [id] });
  }

  screenshot(name: string): Promise<{ path: string }> {
    return this.client.call('screenshot', { window: this.name, name });
  }

  /** What the title bar's close button does: the window may ask first and stay. */
  async close(): Promise<void> {
    await this.client.call('window.close', { window: this.name });
  }

  tree(options: { hidden?: boolean } = {}): Promise<Record<string, unknown>> {
    return this.client.call('tree', { window: this.name, ...options });
  }
}
