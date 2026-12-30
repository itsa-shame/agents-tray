import { type ChildProcess, spawn } from 'node:child_process';
import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import * as net from 'node:net';
import * as path from 'node:path';
import { isWindows } from '../../helpers/paths';
import { CLIENT } from '../clients';
import { processEnv } from '../sandbox/environment';
import type { Sandbox } from '../sandbox/sandbox';

/** The protocol the harness speaks (common/AgentsToolkit.Protocol/BackendProtocol.cs). */
export const BACKEND_PROTOCOL = 4;

/** A notification the backend sent: its method and parameters, in order of arrival. */
export interface BackendNotification {
  readonly method: string;
  readonly params: unknown;
}

/** A refused call: the backend's typed error (BackendErrorCode) and message. */
export class BackendError extends Error {
  constructor(readonly code: number, message: string, readonly data?: unknown) {
    super(message);
  }
}

/**
 * The harness as a client of the sandbox's backend (docs/protocol): the backend of the test build started alone in the
 * sandbox (no app), then JSON-RPC 2.0, one message per line, on its channel — a named pipe named after its folder on
 * Windows (NamedPipeTransport), `backend.sock` elsewhere. Harness-level checks drive the backend's API through it where
 * no screen exists yet; the notifications are kept for `waitFor`.
 */
export class BackendClient {
  readonly notifications: BackendNotification[] = [];
  private readonly pending = new Map<number, { resolve: (value: unknown) => void; reject: (error: Error) => void }>();
  private nextId = 1;
  private buffer = '';
  private readonly listeners = new Set<() => void>();

  private constructor(private readonly socket: net.Socket, readonly process: ChildProcess | null) {
    socket.setEncoding('utf8');
    socket.on('data', (chunk: string) => this.read(chunk));
    socket.on('close', () => {
      for (const { reject } of this.pending.values()) reject(new Error('the backend closed the connection'));
      this.pending.clear();
    });
  }

  /** Starts the sandbox's backend (the test build's, beside its CLI) and connects; `hello` is said. */
  static async start(sandbox: Sandbox, timeoutMs = 30_000): Promise<BackendClient> {
    const cli = CLIENT.cli(sandbox.dataDir);
    const backend = path.join(path.dirname(cli), isWindows ? 'agents-toolkit-backend.exe' : 'agents-toolkit-backend');
    const child = spawn(backend, ['--cli', cli], { env: processEnv(sandbox), stdio: 'ignore', windowsHide: true });
    const socket = await connect(sandbox.dataDir, timeoutMs, child);
    const client = new BackendClient(socket, child);
    await client.call('hello', { protocol: BACKEND_PROTOCOL, client: 'e2e-harness' });
    return client;
  }

  /**
   * Connects to the backend the app under test started (its channel in the sandbox's data folder), as a second client
   * beside the app: the API for what a spec sets up around a screen (a machine added, a folder mapped) and for what it
   * checks behind it. `close()` leaves that backend running.
   */
  static async attach(sandbox: Sandbox, timeoutMs = 30_000): Promise<BackendClient> {
    const socket = await connect(sandbox.dataDir, timeoutMs, null);
    const client = new BackendClient(socket, null);
    await client.call('hello', { protocol: BACKEND_PROTOCOL, client: 'e2e-harness' });
    return client;
  }

  /** A request; its result, or a BackendError with the backend's code. */
  call<T = unknown>(method: string, params?: Record<string, unknown> | null, timeoutMs = 120_000): Promise<T> {
    const id = this.nextId++;
    const message = { jsonrpc: '2.0', id, method, ...(params === undefined || params === null ? {} : { params }) };
    return new Promise<T>((resolve, reject) => {
      const timer = setTimeout(() => {
        this.pending.delete(id);
        reject(new Error(`${method}: no answer in ${timeoutMs} ms`));
      }, timeoutMs);
      this.pending.set(id, {
        resolve: (value) => { clearTimeout(timer); resolve(value as T); },
        reject: (error) => { clearTimeout(timer); reject(error); },
      });
      this.socket.write(`${JSON.stringify(message)}\n`);
    });
  }

  /** The first notification (already received or coming) that passes the test; it fails after the time. */
  waitFor<T = unknown>(method: string, test: (params: T) => boolean = () => true, timeoutMs = 60_000): Promise<T> {
    return new Promise<T>((resolve, reject) => {
      let seen = 0;
      const check = (): boolean => {
        for (; seen < this.notifications.length; seen++) {
          const notification = this.notifications[seen];
          if (notification.method === method && test(notification.params as T)) {
            resolve(notification.params as T);
            return true;
          }
        }
        return false;
      };
      if (check()) return;
      const timer = setTimeout(() => {
        this.listeners.delete(listener);
        reject(new Error(`no ${method} notification passed the test in ${timeoutMs} ms`));
      }, timeoutMs);
      const listener = (): void => {
        if (!check()) return;
        clearTimeout(timer);
        this.listeners.delete(listener);
      };
      this.listeners.add(listener);
    });
  }

  /** Closes this client's connection; the backend goes on serving its other clients. */
  close(): void {
    this.socket.destroy();
  }

  /** Asks the backend to exit, closes the channel, and ends its process if it is still there after a moment. */
  async stop(): Promise<void> {
    try {
      await this.call('backend.exit', null, 5_000);
    } catch {
      // Gone already.
    }
    this.socket.destroy();
    if (this.process && this.process.exitCode === null) {
      await new Promise((resolve) => setTimeout(resolve, 3_000));
      if (this.process.exitCode === null) this.process.kill();
    }
  }

  private read(chunk: string): void {
    this.buffer += chunk;
    for (let end = this.buffer.indexOf('\n'); end >= 0; end = this.buffer.indexOf('\n')) {
      const line = this.buffer.slice(0, end).trim();
      this.buffer = this.buffer.slice(end + 1);
      if (line.length > 0) this.dispatch(JSON.parse(line) as Record<string, unknown>);
    }
  }

  private dispatch(message: Record<string, unknown>): void {
    if (typeof message.id === 'number' && this.pending.has(message.id)) {
      const waiting = this.pending.get(message.id)!;
      this.pending.delete(message.id);
      const error = message.error as { code: number; message: string; data?: unknown } | undefined;
      if (error) waiting.reject(new BackendError(error.code, error.message, error.data));
      else waiting.resolve(message.result);
      return;
    }

    if (typeof message.method === 'string') {
      this.notifications.push({ method: message.method, params: message.params });
      for (const listener of [...this.listeners]) listener();
    }
  }
}

/** The backend's channel address: NamedPipeTransport.NameFor on Windows, the socket file elsewhere. */
export function backendAddress(dataDir: string): string {
  const folder = path.join(dataDir, 'backend');
  if (!isWindows) return path.join(folder, 'backend.sock');

  const full = path.resolve(folder).replace(/[\\/]+$/, '').toUpperCase();
  const hash = crypto.createHash('sha256').update(full, 'utf8').digest('hex').slice(0, 16);
  return `\\\\.\\pipe\\AgentsToolkit-${hash}`;
}

/** The backend's channel once it listens; `child`: the backend this harness started (null: one the app started). */
async function connect(dataDir: string, timeoutMs: number, child: ChildProcess | null): Promise<net.Socket> {
  const address = backendAddress(dataDir);
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    if (child && child.exitCode !== null) throw new Error(`the backend exited with ${child.exitCode} before it listened`);
    if (isWindows || fs.existsSync(address)) {
      const socket = await new Promise<net.Socket | null>((resolve) => {
        const attempt = net.connect(address);
        attempt.once('connect', () => resolve(attempt));
        attempt.once('error', () => resolve(null));
      });
      if (socket) return socket;
    }
    if (Date.now() > deadline) throw new Error(`the backend did not listen on ${address} in ${timeoutMs} ms`);
    await new Promise((resolve) => setTimeout(resolve, 200));
  }
}
