import type { AgentCommand, AgentEvent, AgentInfo } from './types';

interface QueuedCommand extends AgentCommand {
  readonly id: string;
}

/** How long the emulator's poll for its next steps is held open when none are queued. */
const POLL_HOLD_MS = 15_000;
const SEND_TIMEOUT_MS = 30_000;

/** An emulator that registered with the hub: its script goes out through here, its reports come back. */
export class AgentHandle {
  readonly events: AgentEvent[] = [];
  private readonly queue: QueuedCommand[] = [];
  private readonly done = new Map<string, (event: AgentEvent) => void>();
  private waiting: ((commands: QueuedCommand[]) => void) | null = null;
  private nextCommand = 1;

  constructor(readonly id: string, readonly info: AgentInfo) {}

  /** Sends a step and waits until the emulator reports it done (rejects if it failed). */
  async send(command: AgentCommand, timeoutMs = SEND_TIMEOUT_MS): Promise<AgentEvent> {
    const queued = this.enqueue(command);
    const event = await new Promise<AgentEvent>((resolve, reject) => {
      const timer = setTimeout(() => {
        this.done.delete(queued.id);
        reject(new Error(`${this.info.kind} ${this.id} did not finish '${command.type}' within ${timeoutMs} ms.`));
      }, timeoutMs);
      this.done.set(queued.id, (reported) => {
        clearTimeout(timer);
        resolve(reported);
      });
    });
    if (event.ok === false) throw new Error(`${this.info.kind} '${command.type}' failed: ${event.error ?? '?'}`);
    return event;
  }

  /** Queues a step without waiting for it. */
  post(command: AgentCommand): void {
    this.enqueue(command);
  }

  /** @internal The emulator's long poll: the queued steps, or after a while none. */
  takeCommands(): Promise<QueuedCommand[]> {
    if (this.queue.length > 0) return Promise.resolve(this.queue.splice(0));

    return new Promise((resolve) => {
      const timer = setTimeout(() => {
        this.waiting = null;
        resolve([]);
      }, POLL_HOLD_MS);
      this.waiting = (commands) => {
        clearTimeout(timer);
        this.waiting = null;
        resolve(commands);
      };
    });
  }

  /** @internal */
  report(event: AgentEvent): void {
    this.events.push(event);
    if (event.type === 'done' && event.command) {
      this.done.get(event.command)?.(event);
      this.done.delete(event.command);
    }
  }

  /** @internal Commands queued for the kind before this agent registered. */
  adopt(commands: readonly AgentCommand[]): QueuedCommand[] {
    return commands.map((command) => ({ ...command, id: `c${this.nextCommand++}` }));
  }

  private enqueue(command: AgentCommand): QueuedCommand {
    const queued = { ...command, id: `c${this.nextCommand++}` };
    if (this.waiting) {
      this.waiting([queued]);
    } else {
      this.queue.push(queued);
    }
    return queued;
  }
}
