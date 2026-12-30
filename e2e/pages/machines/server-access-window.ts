import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';

const OPEN_TIMEOUT_MS = 30_000;
const CLOSE_TIMEOUT_MS = 10_000;

/**
 * The question before an agent starts on a server (`server-access`; docs/server-access/PLAN.md): what of this
 * computer's the server may have for this launch, a box each, the last answer ticked; Start and Cancel.
 */
export class ServerAccessWindow {
  readonly window: AppWindow;
  readonly guides: Locator;
  readonly memory: Locator;
  readonly sessions: Locator;
  readonly confirm: Locator;
  readonly cancel: Locator;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('server-access');
    const id = (name: string): Locator => this.window.byId(name);
    this.guides = id('access-guides');
    this.memory = id('access-memory');
    this.sessions = id('access-sessions');
    this.confirm = id('access-confirm');
    this.cancel = id('access-cancel');
  }

  /** An MCP server's box. */
  server(name: string): Locator {
    return this.window.byId(`access-server:${name}`);
  }

  /** The window's title ("What build box may have"), once it is open. */
  async waitOpen(timeoutMs = OPEN_TIMEOUT_MS): Promise<string> {
    await this.app.waitForWindow('server-access', timeoutMs);
    return (await this.app.windowInfo('server-access'))?.title ?? '';
  }

  async waitClosed(timeoutMs = CLOSE_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.app.windowNames()).includes('server-access') ? undefined : true, {
      timeoutMs,
      message: () => `The question was still open after ${timeoutMs} ms.`,
    });
  }
}
