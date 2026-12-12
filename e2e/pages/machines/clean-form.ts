import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';
import { RunSteps } from './run-steps';

/** The data kinds a clean also removes (CleanData), as their boxes are named. */
export type CleanKind = 'sign-ins' | 'transcripts' | 'projects';

const CLOSE_TIMEOUT_MS = 10_000;

/**
 * Cleaning a server (CleanMachineView; docs/remote-agents/ui.md, Clean): what goes, the three boxes (ticked at first),
 * the notes for all three and for fewer, the danger button that names the server, then the run, its result and the
 * packages kept. The Clean window shows it alone (`clean-machine`, with Close); Add machine's Clean first shows it in
 * its check step.
 */
export class CleanForm {
  readonly intro: Locator;
  readonly allNote: Locator;
  readonly keepNote: Locator;
  readonly confirm: Locator;
  readonly cancelRun: Locator;
  readonly result: Locator;
  readonly kept: Locator;
  readonly run: RunSteps;

  constructor(private readonly window: AppWindow) {
    this.intro = window.byId('clean-intro');
    this.allNote = window.byId('clean-all-note');
    this.keepNote = window.byId('clean-keep-note');
    this.confirm = window.byId('clean-confirm');
    this.cancelRun = window.byId('clean-cancel-run');
    this.result = window.byId('clean-result');
    this.kept = window.byId('clean-kept');
    this.run = new RunSteps(window);
  }

  box(kind: CleanKind): Locator {
    return this.window.byId(`clean-${kind}`);
  }

  /** Whether each box is ticked now. */
  async ticked(): Promise<Record<CleanKind, boolean>> {
    const read = async (kind: CleanKind): Promise<boolean> => (await this.box(kind).query())?.isChecked === true;
    return { 'sign-ins': await read('sign-ins'), transcripts: await read('transcripts'), projects: await read('projects') };
  }

  /** Unticks the kinds given (they stay on the server), then the danger button; waits for the result. */
  async clean(keep: readonly CleanKind[] = []): Promise<string> {
    for (const kind of keep) await this.box(kind).toggle(false);
    await this.confirm.click();
    const result = await this.result.waitFor({ state: 'visible', timeoutMs: 120_000 });
    return result?.text ?? '';
  }
}

/** The Clean window of a stored server (`clean-machine`): the form and Close. */
export class CleanMachineWindow {
  readonly window: AppWindow;
  readonly form: CleanForm;
  readonly close: Locator;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('clean-machine');
    this.form = new CleanForm(this.window);
    this.close = this.window.byId('clean-close');
  }

  async waitOpen(): Promise<this> {
    await this.app.waitForWindow('clean-machine');
    return this;
  }

  async waitClosed(timeoutMs = CLOSE_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.app.windowNames()).includes('clean-machine') ? undefined : true, {
      timeoutMs,
      message: () => `The Clean window was still open after ${timeoutMs} ms.`,
    });
  }
}
