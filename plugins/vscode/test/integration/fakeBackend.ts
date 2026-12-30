// A stand-in for the tray backend on the real channel of a data folder (a named pipe on Windows, a Unix socket
// elsewhere). It is written apart from the extension's own JSON-RPC code, so a framing or naming bug cannot hide.
import * as crypto from 'crypto';
import * as fs from 'fs';
import * as net from 'net';
import * as path from 'path';

/** The backend's channel for a data folder, computed here the way the backend does. */
export function backendEndpoint(data: string): string {
  const folder = path.join(data, 'backend');
  if (process.platform !== 'win32') return path.join(folder, 'backend.sock');
  const hash = crypto.createHash('sha256').update(path.resolve(folder).toUpperCase(), 'utf8').digest();
  return `\\\\.\\pipe\\AgentsToolkit-${hash.subarray(0, 8).toString('hex')}`;
}

type Message = Record<string, unknown>;

interface Waiter {
  readonly test: () => boolean;
  readonly resolve: () => void;
}

export class FakeBackend {
  attaches: readonly Message[] = [];
  notifications: readonly { method: string; params: Message }[] = [];
  private socket: net.Socket | undefined;
  private pending = new Map<number, (message: Message) => void>();
  private waiters: readonly Waiter[] = [];
  private nextId = 1;

  private constructor(private readonly server: net.Server) {}

  static async start(data: string): Promise<FakeBackend> {
    const endpoint = backendEndpoint(data);
    if (process.platform !== 'win32') {
      fs.mkdirSync(path.dirname(endpoint), { recursive: true });
      fs.rmSync(endpoint, { force: true });
    }
    const server = net.createServer();
    const backend = new FakeBackend(server);
    server.on('connection', (socket) => backend.accept(socket));
    await new Promise<void>((resolve, reject) => {
      server.once('error', reject);
      server.listen(endpoint, resolve);
    });
    return backend;
  }

  /** Waits until `test` holds, checking after every message. */
  until(test: () => boolean, what: string, timeoutMs = 15000): Promise<void> {
    if (test()) return Promise.resolve();
    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => reject(new Error(`Timed out waiting for ${what}.`)), timeoutMs);
      this.waiters = [...this.waiters, { test, resolve: () => (clearTimeout(timer), resolve()) }];
    });
  }

  /** Sends a request to the attached helper and returns its result (an error answer throws). */
  request(method: string, params: Message, timeoutMs = 10000): Promise<unknown> {
    const socket = this.socket;
    if (socket === undefined) return Promise.reject(new Error('No helper is connected.'));
    const id = this.nextId++;
    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => reject(new Error(`${method} was not answered.`)), timeoutMs);
      this.pending.set(id, (message) => {
        clearTimeout(timer);
        if ('error' in message) reject(new Error(JSON.stringify(message.error)));
        else resolve(message.result);
      });
      socket.write(`${JSON.stringify({ jsonrpc: '2.0', id, method, params })}\n`);
    });
  }

  /** Drops the helper's connection, as a backend that ends would. */
  drop(): void {
    this.socket?.destroy();
    this.socket = undefined;
  }

  async stop(): Promise<void> {
    this.drop();
    await new Promise<void>((resolve) => this.server.close(() => resolve()));
  }

  private accept(socket: net.Socket): void {
    this.socket = socket;
    let buffered = '';
    socket.setEncoding('utf8');
    socket.on('data', (chunk: string) => {
      buffered += chunk;
      const lines = buffered.split('\n');
      buffered = lines.pop() ?? '';
      lines.filter((line) => line.trim().length > 0).forEach((line) => this.handle(socket, JSON.parse(line) as Message));
    });
    socket.on('error', () => undefined); // the helper's window may go away at any time
  }

  private handle(socket: net.Socket, message: Message): void {
    if (message.method === 'ide.attach') {
      this.attaches = [...this.attaches, message.params as Message];
      socket.write(`${JSON.stringify({ jsonrpc: '2.0', id: message.id, result: { protocol: 1, pid: process.pid, build: 'test' } })}\n`);
    } else if (typeof message.method === 'string') {
      this.notifications = [...this.notifications, { method: message.method, params: message.params as Message }];
    } else if (typeof message.id === 'number') {
      this.pending.get(message.id)?.(message);
      this.pending.delete(message.id);
    }
    const ready = this.waiters.filter((waiter) => waiter.test());
    this.waiters = this.waiters.filter((waiter) => !ready.includes(waiter));
    ready.forEach((waiter) => waiter.resolve());
  }
}
