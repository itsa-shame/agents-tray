// In-memory connections and a fake workspace, so the JSON-RPC logic runs without sockets or VS Code.
import { WorkspaceHost } from '../../src/core/ide/helper';
import { RpcError } from '../../src/core/rpc/rpcError';
import { MessageTransport } from '../../src/core/rpc/transport';
import { Disposable } from '../../src/core/types';
import { Emitter, FOLDER } from './fakes';

/** One end of an in-memory connection: what it sent, and the other end's lines arriving on the next turn. */
export class MemoryTransport implements MessageTransport {
  sent: readonly string[] = [];
  closed = false;
  failSends = false;
  peer: MemoryTransport | undefined;
  private readonly lines = new Emitter<string>();
  private readonly closes = new Emitter<Error | undefined>();

  send(line: string): Promise<void> {
    if (this.closed || this.failSends) return Promise.reject(new Error('The connection is closed.'));
    this.sent = [...this.sent, line];
    const other = this.peer;
    queueMicrotask(() => other?.receive(line));
    return Promise.resolve();
  }

  /** Delivers raw text as the other end would (its line end dropped, as a transport does). */
  receive(line: string): void {
    if (!this.closed) this.lines.fire(line.replace(/\r?\n$/, ''));
  }

  onLine(listener: (line: string) => void): Disposable {
    return this.lines.event(listener);
  }

  onClose(listener: (error?: Error) => void): Disposable {
    return this.closes.event(listener);
  }

  close(error?: Error): void {
    if (this.closed) return;
    this.closed = true;
    this.closes.fire(error);
    this.peer?.close(error);
  }

  /** The messages it sent, parsed. */
  messages(): readonly Record<string, unknown>[] {
    return this.sent.map((line) => JSON.parse(line) as Record<string, unknown>);
  }
}

/** Two connected ends: what one sends, the other reads. */
export function transportPair(): [MemoryTransport, MemoryTransport] {
  const a = new MemoryTransport();
  const b = new MemoryTransport();
  a.peer = b;
  b.peer = a;
  return [a, b];
}

/** The RpcError a request failed with (the test fails when it succeeded or failed otherwise). */
export async function rpcFailure(request: Promise<unknown>): Promise<RpcError> {
  const outcome = await request.then(
    (value) => ({ failed: false as const, value }),
    (error: unknown) => ({ failed: true as const, error }),
  );
  if (!outcome.failed) throw new Error(`Expected an RpcError, got ${JSON.stringify(outcome.value)}.`);
  if (!(outcome.error instanceof RpcError)) throw new Error(`Expected an RpcError, got ${String(outcome.error)}.`);
  return outcome.error;
}

/** A window's workspace folders, changed by the test. */
export class FakeWorkspace implements WorkspaceHost {
  private current: readonly string[];
  readonly changed = new Emitter<void>();

  constructor(folders: readonly string[] = [FOLDER]) {
    this.current = folders;
  }

  folders(): readonly string[] {
    return this.current;
  }

  set(folders: readonly string[]): void {
    this.current = folders;
    this.changed.fire();
  }

  onFoldersChanged(listener: () => void): Disposable {
    return this.changed.event(listener);
  }
}
