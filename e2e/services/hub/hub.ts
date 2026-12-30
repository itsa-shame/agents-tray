import * as fs from 'node:fs';
import * as http from 'node:http';
import type { AddressInfo } from 'node:net';
import { eventually } from '../../helpers/wait';
import { AgentHandle } from './agent-handle';
import { type Backends, defaultBackends } from './net/backends/state';
import { EmulatorBuilds } from './net/emulator-builds';
import { replayFile } from './net/replay';
import { NetRouter } from './net/router';
import type { NetRoute } from './net/types';
import type { AgentCommand, AgentEvent, AgentInfo, AgentKind, SinkRecord, TerminalRequest } from './types';

const AGENT_TIMEOUT_MS = 30_000;
const SECRET_HEADERS = new Set(['authorization', 'x-api-key', 'cookie', 'proxy-authorization']);

/**
 * The harness hub of one test: a local HTTP server every program in the sandbox reaches through AGENTS_TOOLKIT_HUB.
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
  queueFor(kind: AgentKind, commands: readonly AgentCommand[]): void {
    this.pending.set(kind, [...(this.pending.get(kind) ?? []), ...commands]);
  }

  /** The agents of a kind that registered so far, in order. */
  agentsOf(kind: AgentKind): AgentHandle[] {
    return this.agents.filter((agent) => agent.info.kind === kind);
  }

  /** The first agent of that kind that registered, now or later. */
  waitForAgent(kind: AgentKind, timeoutMs = AGENT_TIMEOUT_MS): Promise<AgentHandle> {
    const known = this.agentsOf(kind)[0];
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
  nthAgent(kind: AgentKind, index: number, timeoutMs = AGENT_TIMEOUT_MS): Promise<AgentHandle> {
    return eventually(() => this.agentsOf(kind)[index], {
      timeoutMs,
      message: () => `No ${kind} agent #${index + 1} registered within ${timeoutMs} ms.`,
    });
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

  /** Every command line the app gave the terminal so far, in order. */
  terminalRequests(): TerminalRequest[] {
    return this.sink('terminal').map((record) => record.body as TerminalRequest);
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
      return this.control(request, response, parts[2], parts[3], body);
    }
    if (request.method === 'POST' && parts[0] === 'sink' && parts.length === 2) {
      return json(response, 200, { ok: true });
    }

    return json(response, 404, { error: `nothing at ${request.method} ${path}` });
  }

  /** `/control/agents/<id>/commands` (the emulator's long poll) and `/control/agents/<id>/events` (its reports). */
  private async control(request: http.IncomingMessage, response: http.ServerResponse, id: string, action: string,
    body: unknown): Promise<void> {
    const agent = this.agents.find((candidate) => candidate.id === id);
    if (!agent) return json(response, 404, { error: `no agent ${id}` });
    if (request.method === 'GET' && action === 'commands') {
      const commands = await agent.takeCommands();
      if (commands.length === 0) {
        response.writeHead(204);
        response.end();
        return;
      }
      return json(response, 200, commands);
    }
    if (request.method === 'POST' && action === 'events') {
      agent.report(body as AgentEvent);
      return json(response, 200, { ok: true });
    }
    return json(response, 404, { error: `nothing at ${request.method} ${request.url}` });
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
