import { eventually } from '../../helpers/wait';
import type { TrayClient } from '../../services/clients';
import type { WindowInfo } from '../../services/engine/protocol';
import type { AppWindow, ElementProps, Locator } from '../../services/engine/locator';
import { AddClaudeForm } from './add-claude-form';

/** A size counts as settled after this many equal reads in a row, this far apart. */
const SETTLED_READS = 3;
const SETTLE_POLL_MS = 150;
const SETTLE_TIMEOUT_MS = 5_000;

/** A subscription's tile as the card binds it (AccountItem over AccountRow). */
export interface TileModel {
  readonly 'Row.Id': string;
  readonly 'Row.Name': string;
  readonly 'Row.Plan': string;
  readonly 'Row.PlanName': string;
  readonly 'Row.IsDefault': boolean;
  readonly 'Row.LaunchName': string;
  readonly 'Row.Tooltip': string;
  readonly 'Row.NoDataText'?: string;
  readonly IsSelected: boolean;
  readonly RingsText: string;
}

/** A subscription's tile id as the card names it: Claude's main one is `main`, the others' main ones their agent. */
export type TileId = 'main' | 'codex' | 'antigravity' | (string & {});

/**
 * The card (the flyout of the tray icon), driven by the ids in docs/testing/harness/ui-ids.md: the tiles
 * (`tile:<subscription>`), the selected tile's details (`details:<subscription>`), the launch line, New agent, "+" and
 * its menu, the Claude form, the running sessions (`session:<id>`) and Recent (`recent:<id>`).
 */
export class CardWindow {
  readonly window: AppWindow;
  readonly launchName: Locator;
  readonly newAgent: Locator;
  readonly addSubscription: Locator;
  readonly viewMenu: Locator;
  readonly history: Locator;
  readonly settings: Locator;
  readonly addForm: AddClaudeForm;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('card');
    this.launchName = this.window.byId('card-launch-name');
    this.newAgent = this.window.byId('card-new-agent');
    this.addSubscription = this.window.byId('card-add-subscription');
    this.viewMenu = this.window.byId('card-view-menu');
    this.history = this.window.byId('card-history');
    this.settings = this.window.byId('card-settings');
    this.addForm = new AddClaudeForm(this.window);
  }

  /** Opens the card the way a click on the tray icon does (a click while it is open hides it). */
  async open(): Promise<this> {
    await this.app.tray.activate();
    await this.app.waitForWindow('card');
    return this;
  }

  /** The card's title and size while it is open. */
  info(): Promise<WindowInfo | undefined> {
    return this.app.windowInfo('card');
  }

  /**
   * The card's height once it stopped changing: the card sizes itself to its content after its first layout (and on
   * macOS the panel grows a moment after it shows), so a height read right after opening may be a passing one.
   */
  async settledHeight(timeoutMs = SETTLE_TIMEOUT_MS): Promise<number> {
    let last: number | undefined;
    let unchanged = 0;
    return eventually(async () => {
      const height = (await this.info())?.height;
      unchanged = height !== undefined && height === last ? unchanged + 1 : 0;
      last = height;
      return unchanged >= SETTLED_READS ? height : undefined;
    }, { timeoutMs, intervalMs: SETTLE_POLL_MS, message: () => `The card's height kept changing (last ${last}).` });
  }

  tile(id: TileId): Locator {
    return this.window.byId(`tile:${id}`);
  }

  details(id: TileId): Locator {
    return this.window.byId(`details:${id}`);
  }

  /** A running session's row (its buttons: `stop`, `focus`, `open-folder`). */
  session(id: string): Locator {
    return this.window.byId(`session:${id}`);
  }

  /** A finished session's row under Recent (its buttons: `resume`, `pin`). */
  recent(id: string): Locator {
    return this.window.byId(`recent:${id}`);
  }

  /** An entry of the menu the card shows (app-drawn), by its id. */
  menuItem(id: string): Locator {
    return this.window.byId(`menu-item:${id}`);
  }

  /** New agent on a subscription's tile: selects the tile, then New agent. */
  async newAgentOn(tile: TileId): Promise<void> {
    await this.tile(tile).click();
    await this.newAgent.click();
  }

  /** "+" and the agent's entry of its menu. */
  async addSubscriptionFor(agent: 'claude' | 'codex' | 'antigravity'): Promise<void> {
    await this.addSubscription.click();
    await this.menuItem(agent).click();
  }

  /** The tiles as shown, left to right. */
  async tiles(): Promise<TileModel[]> {
    const tiles = await this.window.byId('tile:*').queryAll();
    return tiles.filter((tile) => tile.visible)
      .sort((a, b) => (a.bounds?.x ?? 0) - (b.bounds?.x ?? 0) || (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map(tileModelOf);
  }

  async tileModel(id: TileId): Promise<TileModel | null> {
    const tile = await this.tile(id).query();
    return tile ? tileModelOf(tile) : null;
  }
}

function tileModelOf(tile: ElementProps): TileModel {
  return tile.model as unknown as TileModel;
}
