import type { TrayClient } from '../../services/clients';
import type { Locator } from '../../services/engine/locator';
import { SettingsWindow } from './settings-window';

/** Settings › Agents › MCP server: what agents may do with other agents through the tray's own MCP server. */
export class McpPage {
  readonly settings: SettingsWindow;
  readonly openSessions: Locator;
  readonly runHeadless: Locator;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    this.openSessions = this.settings.byId('agents-open-sessions');
    this.runHeadless = this.settings.byId('agents-run-headless');
  }

  get ok(): Locator { return this.settings.ok; }

  /** Opens the settings from the tray menu on Agents › MCP server. */
  async open(): Promise<this> {
    await this.settings.open('Mcp');
    return this;
  }
}
