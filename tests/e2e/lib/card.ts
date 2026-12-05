import type { TrayApp } from './app';
import type { AppWindow, Locator } from './locator';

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

/**
 * The card's window, driven by the ids in docs/testing/harness/ui-ids.md: the tiles (`tile:<subscription>`), the
 * selected tile's details (`details:<subscription>`), the launch line, "+" and its menu, and the Claude form.
 */
export class Card {
  readonly launchName: Locator;
  readonly newAgent: Locator;
  readonly addSubscription: Locator;
  readonly viewMenu: Locator;
  readonly addName: Locator;
  readonly addToken: Locator;
  readonly addGetToken: Locator;
  readonly addError: Locator;
  readonly addConfirm: Locator;

  private constructor(readonly window: AppWindow) {
    this.launchName = window.byId('card-launch-name');
    this.newAgent = window.byId('card-new-agent');
    this.addSubscription = window.byId('card-add-subscription');
    this.viewMenu = window.byId('card-view-menu');
    this.addName = window.byId('card-add-name');
    this.addToken = window.byId('card-add-token');
    this.addGetToken = window.byId('card-add-get-token');
    this.addError = window.byId('card-add-error');
    this.addConfirm = window.byId('card-add-confirm');
  }

  /** Opens the card the way a click on the tray icon does. */
  static async open(app: TrayApp): Promise<Card> {
    await app.tray.activate();
    return new Card(await app.waitForWindow('card'));
  }

  tile(id: string): Locator {
    return this.window.byId(`tile:${id}`);
  }

  details(id: string): Locator {
    return this.window.byId(`details:${id}`);
  }

  /** An entry of the menu the card shows (app-drawn), by its id. */
  menuItem(id: string): Locator {
    return this.window.byId(`menu-item:${id}`);
  }

  /** The tiles as shown, left to right. */
  async tiles(): Promise<TileModel[]> {
    const tiles = await this.window.byId('tile:*').queryAll();
    return tiles.filter((tile) => tile.visible)
      .sort((a, b) => (a.bounds?.x ?? 0) - (b.bounds?.x ?? 0) || (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map((tile) => tile.model as unknown as TileModel);
  }

  async tileModel(id: string): Promise<TileModel | null> {
    const tile = await this.tile(id).query();
    return (tile?.model as unknown as TileModel | undefined) ?? null;
  }
}
