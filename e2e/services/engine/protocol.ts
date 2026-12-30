/**
 * The values of the engine's protocol 1 (docs/testing/harness/README.md, Engine protocol) that every client's engine
 * answers with. The wire itself is engine-client.ts; locators are locator.ts.
 */

/** An entry of a menu the app showed (MenuData in AgentsToolkit.TestEngine). */
export interface MenuItem {
  readonly type: 'command' | 'submenu' | 'separator';
  readonly text?: string;
  readonly checked?: boolean;
  readonly enabled?: boolean;
  readonly items?: readonly MenuItem[];
}

/** A question the app asked (EngineDialogs): its kind (`alert`, `confirm`, `choose`), texts and buttons. */
export interface DialogInfo {
  readonly dialog: string;
  readonly title: string;
  readonly message: string;
  readonly buttons: readonly string[];
}

/**
 * What the tray icon shows (`tray.state`): the badge's label (null without one), the sessions it counts, the robot's
 * face and the colour of the lamp on its antenna (null without one).
 */
export interface TrayState {
  readonly tooltip: string | null;
  readonly sessions: number;
  readonly working: number;
  /** The sessions that wait for the user's answer. */
  readonly waiting: number;
  /** The sessions whose turn ended since the card was last open. */
  readonly finished: number;
  readonly face: 'mark' | 'neutral' | 'surprised' | 'rolling';
  readonly lamp: 'yellow' | 'green' | null;
  readonly badge: string | null;
  /** The icon handed to the tray is the one drawn for this state. */
  readonly drawn: boolean;
}

/** One of the app's windows (`windows`): card, history, settings, and remote agents' windows of their own. */
export interface WindowInfo {
  readonly name: WindowName;
  readonly title?: string;
  readonly page?: string;
  readonly width?: number;
  readonly height?: number;
  /** The settings: how many pixels of the open page lie outside the window until it is scrolled. */
  readonly hiddenHeight?: number;
  /** The same of the tree of pages. */
  readonly hiddenNavHeight?: number;
}

export type WindowName =
  'card' | 'history' | 'settings' | 'add-machine' | 'add-subscription' | 'clean-machine' | 'folder-review'
  | 'memory-browser' | 'server-access';

/** A global shortcut's action (HotkeyAction). */
export type HotkeyAction = 'toggleCard' | 'newAgent' | 'history';

/** The protocol version this client speaks (`engine.json` announces the engine's). */
export const ENGINE_PROTOCOL = 1;
