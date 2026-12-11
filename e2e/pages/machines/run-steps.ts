import { eventually } from '../../helpers/wait';
import type { ElementProps, Locator } from '../../services/engine/locator';

/** A step of a run as its list draws it (RunStepRow): `prepare`, `agent:Claude`; its state and whether it is current. */
export interface RunStepModel {
  readonly id: string;
  readonly Key: string;
  readonly Name: string;
  /** `Running`, `Done`, `Skipped`, `Unavailable`, `Failed`; absent while it waits. */
  readonly State?: string;
  readonly Note: string;
  readonly IsCurrent: boolean;
}

/** Where a run's list lives: a window, or a control of one (ids are looked up inside it). */
export interface Scope {
  byId(id: string): Locator;
}

const RUN_TIMEOUT_MS = 120_000;
const POLL_MS = 250;

/**
 * A setup's, an update's or a clean's run (RunStepsView; docs/remote-agents/ui.md): the steps (`run-steps`, rows
 * `run-step:<step>[:<agent>]`), the output and its toggle, and the failure. The same list in Add machine, the Clean
 * window and Settings › Machines (an update); several in one window are told apart by which is shown.
 */
export class RunSteps {
  readonly list: Locator;
  readonly output: Locator;
  readonly outputToggle: Locator;
  readonly failure: Locator;

  constructor(private readonly scope: Scope) {
    this.list = scope.byId('run-steps');
    this.output = scope.byId('run-output');
    this.outputToggle = scope.byId('run-output-toggle');
    this.failure = scope.byId('run-failure');
  }

  step(key: string): Locator {
    return this.scope.byId(`run-step:${key}`);
  }

  /** The shown list's steps, top to bottom. */
  async steps(): Promise<RunStepModel[]> {
    const rows = await this.scope.byId('run-step:*').queryAll();
    return rows.filter((row) => row.visible)
      .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map((row: ElementProps) => ({ ...(row.model as unknown as RunStepModel), id: row.id ?? '' }));
  }

  /** Waits until a step is in that state (`Done`, `Failed`…). */
  async waitForStep(key: string, state: string, timeoutMs = RUN_TIMEOUT_MS): Promise<void> {
    await this.step(key).waitFor({ match: { 'model.State': state }, timeoutMs });
  }

  /** Waits until no step runs and none waits any more: the run ended (well or not). */
  async waitForEnd(timeoutMs = RUN_TIMEOUT_MS): Promise<RunStepModel[]> {
    return eventually(async () => {
      const steps = await this.steps();
      const settled = steps.length > 0 && steps.every((step) => step.State && step.State !== 'Running');
      const failed = steps.some((step) => step.State === 'Failed');
      return settled || failed ? steps : undefined;
    }, { timeoutMs, intervalMs: POLL_MS, message: async () => `The run did not end: ${JSON.stringify(await this.steps())}` });
  }

  /** Whether a failure shows now (a window may hold two runs, Add machine's setup and its Clean first: either). */
  async failureShown(): Promise<boolean> {
    return (await this.failure.queryAll()).some((failure) => failure.visible);
  }

  /** The failure's texts (the title, the reason worded, the raw detail), once it shows. */
  async failureTexts(timeoutMs = RUN_TIMEOUT_MS): Promise<readonly string[]> {
    const failure = await this.failure.waitFor({ state: 'visible', timeoutMs });
    return failure?.texts ?? [];
  }
}
