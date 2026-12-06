import * as fs from 'node:fs';
import * as http from 'node:http';
import type { AddressInfo } from 'node:net';
import { type Backends, defaultBackends } from './net/backends';
import { EmulatorBuilds } from './net/emulatorBuilds';
import { replayFile } from './net/replay';
import { NetRouter } from './net/router';
import type { NetRoute } from './net/types';

/** Something a program in the sandbox sent outward, as the hub received it. */
export interface SinkRecord {
  readonly seq: number;
  readonly time: string;
  readonly method: string;
  readonly path: string;
  readonly kind: string;
  /** For `/net` records: the host the program meant to reach, and the query it sent. */
  readonly host?: string;
  readonly query?: string;
  /** The request's headers, secrets (authorization, keys, cookies) left out. */
  readonly headers: Readonly<Record<string, string>>;
  readonly body: unknown;
}

/** What an emulator tells the hub when it starts (ClaudeEmulator.Describe). */
export interface AgentInfo {
  readonly kind: string;
  readonly pid: number;
  readonly sessionId?: string;
  readonly cwd?: string;
  readonly version?: string;
  readonly args?: readonly string[];
  readonly account?: string | null;
  readonly hasToken?: boolean;
  readonly executable?: string;
  /** Claude: the version its background updater installed as the session started; null when there was none. */
  readonly updatedTo?: string | null;
  /** Codex: the folder it runs on (CODEX_HOME, else ~/.codex); agy: its --gemini_dir folder. */
  readonly codexHome?: string;
  readonly geminiDir?: string;
  /** agy: whether its folder held a login once it started (it signs in first when not). */
  readonly signedIn?: boolean;
  /** The agent's environment as the app gave it; a variable named like a secret reads `<set>` (EnvironmentReport). */
  readonly env?: Readonly<Record<string, string>>;
}

/** A step of an emulator's script; `type` picks it (prompt, status, statusline, rename, exit). */
export interface AgentCommand {
  readonly type: string;
  readonly [field: string]: unknown;
}

export interface AgentEvent {
  readonly type: string;
  readonly command?: string;
  readonly ok?: boolean;
  readonly error?: string;
  readonly [field: string]: unknown;
}

interface QueuedCommand extends AgentCommand {
  readonly id: string;
}

const POLL_HOLD_MS = 15_000;
const SECRET_HEADERS = new Set(['authorization', 'x-api-key', 'cookie', 'proxy-authorization']);

/** An emulator that registered with the hub: its script goes out through here, its reports come back. */
export class AgentHandle {
  readonly events: AgentEvent[] = [];
  private readonly queue: QueuedCommand[] = [];
  private readonly done = new Map<string, (event: AgentEvent) => void>();
  private waiting: ((commands: QueuedCommand[]) => void) | null = null;
  private nextCommand = 1;

  constructor(readonly id: string, readonly info: AgentInfo) {}

  /** Sends a step and waits until the emulator reports it done (rejects if it failed). */
  async send(command: AgentCommand, timeoutMs = 30_000): Promise<AgentEvent> {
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

/**
 * The harness hub of one test: a local HTTP server every program in the sandbox reaches through AGENTS_TRAY_HUB.
 * `/control` registers the emulators and hands them their scripts (long poll); `/sink` records whatever a stand-in
 * sends outward (a terminal's request). Every request is kept in `records` (secret headers left out) and can be saved
 * as sink.jsonl. `/net/<host>/<path>` is its copy of the internet: the agents' install sources and backends.
 */
export class Hub {
  readonly records: SinkRecord[] = [];
  readonly agents: AgentHandle[] = [];
  /** What the emulated backends report (limits, quota, plan, latest versions); a test may change it at any time. */
  backends: Backends = defaultBackends();
  /** Every agent download: the emulator build carrying the version asked for. */
  readonly builds: EmulatorBuilds;
  private readonly routes: NetRoute[] = [];
  private readonly router = new NetRouter(() => this.backends, this.routes);
  private readonly pending = new Map<string, AgentCommand[]>();
  private readonly agentWaiters: Array<{ kind: string; resolve: (agent: AgentHandle) => void }> = [];
  private seq = 0;

  private constructor(private readonly server: http.Server, readonly url: string, emulator: () => string) {
    this.builds = new EmulatorBuilds(emulator);
  }

  /** @param emulator The emulator build every agent download is made of (read when first needed). */
  static async start(emulator: () => string): Promise<Hub> {
    const server = http.createServer();
    await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
    const { port } = server.address() as AddressInfo;
    const hub = new Hub(server, `http://127.0.0.1:${port}/`, emulator);
    server.on('request', (request, response) => {
      hub.handle(request, response).catch((error: unknown) => {
        response.writeHead(500, { 'content-type': 'text/plain' });
        response.end(String(error));
      });
    });
    return hub;
  }

  /** Steps the next agent of that kind runs as soon as it starts. */
  queueFor(kind: string, commands: readonly AgentCommand[]): void {
    this.pending.set(kind, [...(this.pending.get(kind) ?? []), ...commands]);
  }

  /** The first agent of that kind that registered, now or later. */
  waitForAgent(kind: string, timeoutMs = 30_000): Promise<AgentHandle> {
    const known = this.agents.find((agent) => agent.info.kind === kind);
    if (known) return Promise.resolve(known);

    return new Promise((resolve, reject) => {
      const waiter = { kind, resolve: (agent: AgentHandle) => { clearTimeout(timer); resolve(agent); } };
      const timer = setTimeout(() => {
        this.agentWaiters.splice(this.agentWaiters.indexOf(waiter), 1);
        reject(new Error(`No ${kind} agent registered within ${timeoutMs} ms.`));
      }, timeoutMs);
      this.agentWaiters.push(waiter);
    });
  }

  /** The index-th agent of a kind to register (0 = the first), once it has: for several runs of one agent in a test. */
  async nthAgent(kind: string, index: number, timeoutMs = 30_000): Promise<AgentHandle> {
    const deadline = Date.now() + timeoutMs;
    for (;;) {
      const found = this.agents.filter((agent) => agent.info.kind === kind)[index];
      if (found) return found;
      if (Date.now() > deadline) throw new Error(`No ${kind} agent #${index + 1} registered within ${timeoutMs} ms.`);
      await new Promise((resolve) => setTimeout(resolve, 100));
    }
  }

  /** Serves more of the internet (install sources) ahead of the built-in backends. */
  addRoute(route: NetRoute): void {
    this.routes.push(route);
  }

  /**
   * Replays a recorded fixture (record mode, record/fixture.ts) ahead of everything else: the requests it recorded get
   * the recorded answers; the rest is served as before.
   */
  replay(file: string): void {
    this.routes.unshift(replayFile(file));
  }

  /** What programs sent to the internet, optionally only to one host and under one path. */
  net(host?: string, pathPrefix = '/'): SinkRecord[] {
    return this.records.filter((record) => record.kind === 'net' && (host === undefined || record.host === host) &&
      record.path.startsWith(pathPrefix));
  }

  /** The sink's records of one kind (`terminal`, …). */
  sink(kind: string): SinkRecord[] {
    return this.records.filter((record) => record.kind === kind && record.path.startsWith('/sink/'));
  }

  save(file: string): void {
    fs.writeFileSync(file, this.records.map((record) => JSON.stringify(record)).join('\n') + '\n');
  }

  /** Ends every registered emulator still running (before its sandbox goes: it may hold a folder there). */
  endAgents(): void {
    for (const agent of this.agents) {
      try {
        process.kill(agent.info.pid);
      } catch {
        // Already gone.
      }
    }
  }

  /** Ends every registered emulator still running, then stops listening. */
  async stop(): Promise<void> {
    this.endAgents();
    await new Promise<void>((resolve) => {
      this.server.closeAllConnections();
      this.server.close(() => resolve());
    });
  }

  private async handle(request: http.IncomingMessage, response: http.ServerResponse): Promise<void> {
    const url = new URL(request.url ?? '/', this.url);
    const body = await readBody(request);
    const net = NetRouter.parse(url, request.method ?? 'GET', request.headers, body);
    this.record(request, net ? net.path : url.pathname, body, net ? { host: net.host, query: url.search } : undefined);
    if (net) return this.router.answer(net, response, this.url);

    const path = url.pathname;
    const parts = path.split('/').filter(Boolean);
    if (request.method === 'POST' && parts[0] === 'control' && parts[1] === 'agents' && parts.length === 2) {
      return json(response, 200, this.register(body as AgentInfo));
    }
    if (parts[0] === 'control' && parts[1] === 'agents' && parts.length === 4) {
      const agent = this.agents.find((candidate) => candidate.id === parts[2]);
      if (!agent) return json(response, 404, { error: `no agent ${parts[2]}` });
      if (request.method === 'GET' && parts[3] === 'commands') {
        const commands = await agent.takeCommands();
        if (commands.length === 0) {
          response.writeHead(204);
          response.end();
          return;
        }
        return json(response, 200, commands);
      }
      if (request.method === 'POST' && parts[3] === 'events') {
        agent.report(body as AgentEvent);
        return json(response, 200, { ok: true });
      }
    }
    if (request.method === 'POST' && parts[0] === 'sink' && parts.length === 2) {
      return json(response, 200, { ok: true });
    }

    return json(response, 404, { error: `nothing at ${request.method} ${path}` });
  }

  private register(info: AgentInfo): { id: string; commands: AgentCommand[] } {
    const agent = new AgentHandle(`a${this.agents.length + 1}`, info);
    this.agents.push(agent);
    const commands = agent.adopt(this.pending.get(info.kind) ?? []);
    this.pending.delete(info.kind);
    for (const waiter of this.agentWaiters.filter((candidate) => candidate.kind === info.kind)) {
      this.agentWaiters.splice(this.agentWaiters.indexOf(waiter), 1);
      waiter.resolve(agent);
    }
    return { id: agent.id, commands };
  }

  private record(request: http.IncomingMessage, path: string, body: unknown,
    net?: { host: string; query: string }): void {
    const parts = path.split('/').filter(Boolean);
    const headers: Record<string, string> = {};
    for (const [name, value] of Object.entries(request.headers)) {
      if (!SECRET_HEADERS.has(name) && typeof value === 'string') headers[name] = value;
    }
    // The long poll is the emulators' heartbeat, not something they sent: left out of the record.
    if (!net && request.method === 'GET' && parts[0] === 'control') return;

    this.records.push({
      seq: ++this.seq,
      time: new Date().toISOString(),
      method: request.method ?? 'GET',
      path,
      kind: net ? 'net' : parts[0] === 'sink' ? parts[1] ?? '' : parts[0] ?? '',
      ...(net ? { host: net.host, query: net.query } : {}),
      headers,
      body,
    });
  }
}

function readBody(request: http.IncomingMessage): Promise<unknown> {
  return new Promise((resolve, reject) => {
    const chunks: Buffer[] = [];
    request.on('data', (chunk: Buffer) => chunks.push(chunk));
    request.on('error', reject);
    request.on('end', () => {
      const text = Buffer.concat(chunks).toString('utf8');
      if (text.length === 0) return resolve(null);
      try {
        resolve(JSON.parse(text));
      } catch {
        resolve(text);
      }
    });
  });
}

function json(response: http.ServerResponse, status: number, value: unknown): void {
  response.writeHead(status, { 'content-type': 'application/json' });
  response.end(JSON.stringify(value));
}
