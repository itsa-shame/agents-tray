import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';

const OPEN_TIMEOUT_MS = 30_000;
const CLOSE_TIMEOUT_MS = 10_000;

/**
 * The review before a folder's first copy to a server (`folder-review`; docs/remote-agents/ui.md): what the folder is,
 * git's rules and what git ignores now, the own patterns, the line-ending question (LF recommended, refused while the
 * tree has uncommitted changes), Copy and start / Copy and Cancel.
 */
export class FolderReviewWindow {
  readonly window: AppWindow;
  readonly intro: Locator;
  readonly gitRules: Locator;
  readonly ignoredNow: Locator;
  readonly patterns: Locator;
  readonly crlf: Locator;
  readonly lf: Locator;
  readonly keepCrlf: Locator;
  readonly uncommitted: Locator;
  readonly error: Locator;
  readonly confirm: Locator;
  readonly cancel: Locator;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('folder-review');
    const id = (name: string): Locator => this.window.byId(name);
    this.intro = id('review-intro');
    this.gitRules = id('review-git-rules');
    this.ignoredNow = id('review-ignored-now');
    this.patterns = id('review-patterns');
    this.crlf = id('review-crlf');
    this.lf = id('review-crlf:Lf');
    this.keepCrlf = id('review-crlf:Crlf');
    this.uncommitted = id('review-crlf-uncommitted');
    this.error = id('review-error');
    this.confirm = id('review-confirm');
    this.cancel = id('review-cancel');
  }

  /** The window's title ("Copy folder to build box"), once it is open. */
  async waitOpen(timeoutMs = OPEN_TIMEOUT_MS): Promise<string> {
    await this.app.waitForWindow('folder-review', timeoutMs);
    return (await this.app.windowInfo('folder-review'))?.title ?? '';
  }

  async waitClosed(timeoutMs = CLOSE_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.app.windowNames()).includes('folder-review') ? undefined : true, {
      timeoutMs,
      message: () => `The review was still open after ${timeoutMs} ms.`,
    });
  }

  /** The lines a read-only box shows (git's rules, what git ignores now). */
  async lines(box: Locator): Promise<string[]> {
    const text = (await box.query())?.text ?? '';
    return text.split('\n').filter((line) => line.length > 0);
  }

  /** The own patterns typed, then the answer confirmed. */
  async confirmWith(patterns?: readonly string[]): Promise<void> {
    if (patterns) await this.patterns.fill(patterns.join('\n'));
    await this.confirm.click();
  }
}
