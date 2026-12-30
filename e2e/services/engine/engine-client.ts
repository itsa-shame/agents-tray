import * as net from 'node:net';

/** One line of the engine's journal (ui-actions.jsonl), as JournalEntry in AgentsToolkit.TestEngine writes it. */
export interface JournalEntry {
  readonly seq: number;
  readonly time: string;
  readonly origin: 'user' | 'engine' | 'app';
  readonly kind: string;
  readonly action?: string;
  readonly window?: string;
  readonly target?: string;
  readonly elementType?: string;
  readonly args?: Readonly<Record<string, unknown>>;
  readonly before?: Readonly<Record<string, unknown>>;
  readonly after?: Readonly<Record<string, unknown>>;
}

/** A JSON-RPC error the engine answered (RpcErrorCodes in AgentsToolkit.TestEngine). */
export class EngineError extends Error {
  constructor(readonly method: string, readonly code: number, message: string, readonly data?: unknown) {
    super(`${method}: ${message}`);
    this.name = 'EngineError';
  }
}

interface Pending {
  readonly method: string;
  readonly resolve: (value: unknown) => void;
  readonly reject: (error: Error) => void;
  readonly timer: NodeJS.Timeout;
}

const DEFAULT_CALL_TIMEOUT_MS = 30_000;

/**
 * The test's end of the engine's control channel: JSON-RPC 2.0, one JSON object per line, over the named pipe
 * (Windows) or Unix socket the engine announced. Keeps every journal notification in order of its seq.
 */
export class EngineClient {
  private readonly pending = new Map<number, Pending>();
  private readonly entries: JournalEntry[] = [];
  private readonly listeners = new Set<(entry: JournalEntry) => void>();
  private nextId = 1;
  private buffer = '';
  private closed = false;

  private constructor(private readonly socket: net.Socket) {
    socket.setEncoding('utf8');
    socket.on('data', (chunk: string) => this.receive(chunk));
    socket.on('close', () => this.fail(new Error('The engine closed the connection.')));
    socket.on('error', (error) => this.fail(error));
  }

  static connect(address: string, timeoutMs = 10_000): Promise<EngineClient> {
    return new Promise((resolve, reject) => {
      const socket = net.connect(address);
      const timer = setTimeout(() => {
        socket.destroy();
        reject(new Error(`Could not connect to the engine at ${address} within ${timeoutMs} ms.`));
      }, timeoutMs);
      socket.once('connect', () => {
        clearTimeout(timer);
        resolve(new EngineClient(socket));
      });
      socket.once('error', (error) => {
        clearTimeout(timer);
        reject(error);
      });
    });
  }

  /** Every journal entry received so far, in order. */
  get journal(): readonly JournalEntry[] {
    return [...this.entries].sort((a, b) => a.seq - b.seq);
  }

  call<T = unknown>(method: string, params: object = {}, timeoutMs = DEFAULT_CALL_TIMEOUT_MS): Promise<T> {
    if (this.closed) return Promise.reject(new Error(`${method}: the connection to the engine is closed.`));

    const id = this.nextId++;
    return new Promise<T>((resolve, reject) => {
      const timer = setTimeout(() => {
        this.pending.delete(id);
        reject(new Error(`${method}: no answer from the engine within ${timeoutMs} ms.`));
      }, timeoutMs);
      this.pending.set(id, { method, resolve: resolve as (value: unknown) => void, reject, timer });
      this.socket.write(JSON.stringify({ jsonrpc: '2.0', id, method, params }) + '\n');
    });
  }

  /** Waits for a journal entry (already received or coming) that matches. */
  waitForJournal(predicate: (entry: JournalEntry) => boolean, timeoutMs = 10_000): Promise<JournalEntry> {
    const seen = this.journal.find(predicate);
    if (seen) return Promise.resolve(seen);

    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => {
        this.listeners.delete(listener);
        reject(new Error(`No matching journal entry within ${timeoutMs} ms.`));
      }, timeoutMs);
      const listener = (entry: JournalEntry): void => {
        if (!predicate(entry)) return;
        clearTimeout(timer);
        this.listeners.delete(listener);
        resolve(entry);
      };
      this.listeners.add(listener);
    });
  }

  close(): void {
    this.closed = true;
    this.socket.end();
    this.socket.destroy();
  }

  private receive(chunk: string): void {
    this.buffer += chunk;
    let newline = this.buffer.indexOf('\n');
    while (newline >= 0) {
      const line = this.buffer.slice(0, newline).trim();
      this.buffer = this.buffer.slice(newline + 1);
      if (line.length > 0) this.dispatch(line);
      newline = this.buffer.indexOf('\n');
    }
  }

  private dispatch(line: string): void {
    let message: { id?: number; method?: string; params?: unknown; result?: unknown; error?: { code: number; message: string; data?: unknown } };
    try {
      message = JSON.parse(line);
    } catch {
      return;
    }

    if (message.method === 'journal' && message.params) {
      const entry = message.params as JournalEntry;
      this.entries.push(entry);
      for (const listener of [...this.listeners]) listener(entry);
      return;
    }

    if (typeof message.id !== 'number') return;
    const pending = this.pending.get(message.id);
    if (!pending) return;

    this.pending.delete(message.id);
    clearTimeout(pending.timer);
    if (message.error) {
      pending.reject(new EngineError(pending.method, message.error.code, message.error.message, message.error.data));
    } else {
      pending.resolve(message.result);
    }
  }

  private fail(error: Error): void {
    this.closed = true;
    for (const [id, pending] of this.pending) {
      clearTimeout(pending.timer);
      pending.reject(new Error(`${pending.method}: ${error.message}`));
      this.pending.delete(id);
    }
  }
}
