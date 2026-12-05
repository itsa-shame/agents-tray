import type { EngineClient } from './engineClient';

/** A control's properties as the engine reports them (ElementProps in AgentsTray.TestEngine). */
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

export type WaitState = 'attached' | 'detached' | 'visible' | 'hidden' | 'enabled' | 'disabled';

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

  click(options: { button?: 'primary' | 'secondary'; taps?: 1 | 2 } = {}): Promise<ElementProps> {
    return this.client.call('click', { target: this.target, ...options });
  }

  fill(text: string, options: { submit?: boolean } = {}): Promise<ElementProps> {
    return this.client.call('fill', { target: this.target, text, ...options });
  }

  toggle(value?: boolean): Promise<ElementProps> {
    return this.client.call('toggle', { target: this.target, value });
  }

  /** Picks an option by its value (a select drawn by the app: opens it and taps the option's row). */
  select(value: string): Promise<ElementProps> {
    return this.client.call('select', { target: this.target, value });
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

  tree(options: { hidden?: boolean } = {}): Promise<Record<string, unknown>> {
    return this.client.call('tree', { window: this.name, ...options });
  }
}
