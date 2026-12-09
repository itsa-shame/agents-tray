import { describeError } from '../errors';
import { Clock, Disposable, Logger } from '../types';
import { encodeLine } from './framing';
import {
  classify, errorMessage, notificationMessage, requestMessage, resultMessage, RpcErrorBody, RpcId,
} from './message';
import { ConnectionClosedError, RpcCodes, RpcError, RpcTimeoutError } from './rpcError';
import { MessageTransport } from './transport';

/** A request handler's answer, and what to do once that answer was written (e.g. close the window). */
export interface Reply {
  readonly result: unknown;
  readonly afterSend?: () => void;
}

export function reply(result: unknown, afterSend?: () => void): Reply {
  return afterSend === undefined ? { result } : { result, afterSend };
}

/** Answers a request; throws RpcError for an error answer (anything else answers -32603). */
export type RequestHandler = (params: unknown) => Reply | Promise<Reply>;
export type NotificationHandler = (params: unknown) => void;

interface Pending {
  readonly resolve: (value: unknown) => void;
  readonly reject: (error: Error) => void;
  readonly timer: Disposable;
}

function errorBodyOf(error: unknown): RpcErrorBody {
  return error instanceof RpcError
    ? { code: error.code, message: error.message, data: error.data }
    : { code: RpcCodes.internalError, message: describeError(error) };
}

/**
 * One end of a JSON-RPC 2.0 connection: requests and notifications both ways, integer ids counting up, answers matched
 * by id, a timeout per request, error answers for unknown methods and unreadable lines. When the connection ends, every
 * request still waiting fails with ConnectionClosedError.
 */
export class RpcPeer implements Disposable {
  private nextId = 1;
  private pending: ReadonlyMap<RpcId, Pending> = new Map();
  private requestHandlers: ReadonlyMap<string, RequestHandler> = new Map();
  private notificationHandlers: ReadonlyMap<string, NotificationHandler> = new Map();
  private closeListeners: readonly ((error?: Error) => void)[] = [];
  private closed = false;
  private readonly subscriptions: readonly Disposable[];

  constructor(
    private readonly transport: MessageTransport,
    private readonly clock: Clock,
    private readonly logger: Logger,
  ) {
    this.subscriptions = [
      transport.onLine((line) => this.receive(line)),
      transport.onClose((error) => this.closedBy(error)),
    ];
  }

  get isClosed(): boolean {
    return this.closed;
  }

  onRequest(method: string, handler: RequestHandler): void {
    this.requestHandlers = new Map([...this.requestHandlers, [method, handler]]);
  }

  onNotification(method: string, handler: NotificationHandler): void {
    this.notificationHandlers = new Map([...this.notificationHandlers, [method, handler]]);
  }

  /** Runs once the connection ended (at once, on the next turn, when it already has). */
  onClose(listener: (error?: Error) => void): Disposable {
    if (this.closed) {
      queueMicrotask(() => listener());
      return { dispose: () => undefined };
    }
    this.closeListeners = [...this.closeListeners, listener];
    return { dispose: () => (this.closeListeners = this.closeListeners.filter((known) => known !== listener)) };
  }

  /** Sends a request; settles with its result, or fails with RpcError, RpcTimeoutError or ConnectionClosedError. */
  request(method: string, params: unknown, timeoutMs: number): Promise<unknown> {
    if (this.closed) return Promise.reject(new ConnectionClosedError());
    const id = this.nextId++;
    return new Promise((resolve, reject) => {
      const timer = this.clock.setTimeout(() => this.settle(id)?.reject(new RpcTimeoutError(method, timeoutMs)), timeoutMs);
      this.pending = new Map([...this.pending, [id, { resolve, reject, timer }]]);
      this.transport.send(encodeLine(requestMessage(id, method, params))).catch((error: unknown) => {
        this.settle(id)?.reject(new ConnectionClosedError(describeError(error)));
      });
    });
  }

  /** Sends a notification; false when the connection is gone (nothing to retry: the next attach carries the state). */
  notify(method: string, params: unknown): Promise<boolean> {
    return this.sendQuietly(notificationMessage(method, params));
  }

  close(): void {
    if (this.closed) return;
    this.transport.close();
    this.closedBy(undefined);
  }

  dispose(): void {
    this.close();
  }

  private receive(line: string): void {
    const message = classify(line);
    switch (message.kind) {
      case 'request':
        void this.serve(message.id, message.method, message.params);
        return;
      case 'notification':
        this.deliver(message.method, message.params);
        return;
      case 'result':
        if (message.id === null || !this.settle(message.id)?.resolve(message.result)) this.unmatched(message.id);
        return;
      case 'error': {
        const { code, message: text, data } = message.error;
        if (message.id === null) this.logger.warn(`The backend reported an error: ${text}`);
        else if (!this.settle(message.id)?.reject(new RpcError(code, text, data))) this.unmatched(message.id);
        return;
      }
      case 'invalid':
        this.logger.warn(`Unreadable message from the backend: ${message.message}`);
        void this.sendQuietly(errorMessage(message.id, { code: message.code, message: message.message }));
    }
  }

  private async serve(id: RpcId, method: string, params: unknown): Promise<void> {
    const handler = this.requestHandlers.get(method);
    if (handler === undefined) {
      await this.sendQuietly(errorMessage(id, { code: RpcCodes.methodNotFound, message: `No method ${method}.` }));
      return;
    }

    let answer: Reply;
    try {
      answer = await handler(params);
    } catch (error) {
      await this.sendQuietly(errorMessage(id, errorBodyOf(error)));
      return;
    }

    if (!(await this.sendQuietly(resultMessage(id, answer.result)))) return;
    try {
      answer.afterSend?.();
    } catch (error) {
      this.logger.error(`After answering ${method}: ${describeError(error)}`);
    }
  }

  private deliver(method: string, params: unknown): void {
    const handler = this.notificationHandlers.get(method);
    if (handler === undefined) return; // a notification this build does not know: nothing to do
    try {
      handler(params);
    } catch (error) {
      this.logger.error(`Handling ${method}: ${describeError(error)}`);
    }
  }

  /** Takes a waiting request out (its timer stopped); returns callbacks that report whether there was one. */
  private settle(id: RpcId): { resolve(value: unknown): boolean; reject(error: Error): boolean } | undefined {
    const waiting = this.pending.get(id);
    if (waiting === undefined) return undefined;
    this.pending = new Map([...this.pending].filter(([known]) => known !== id));
    waiting.timer.dispose();
    return {
      resolve: (value) => (waiting.resolve(value), true),
      reject: (error) => (waiting.reject(error), true),
    };
  }

  private unmatched(id: RpcId | null): void {
    this.logger.warn(`An answer for no waiting request (id ${String(id)}).`);
  }

  private async sendQuietly(message: object): Promise<boolean> {
    if (this.closed) return false;
    try {
      await this.transport.send(encodeLine(message));
      return true;
    } catch (error) {
      this.logger.warn(`Could not write to the backend: ${describeError(error)}`);
      return false;
    }
  }

  private closedBy(error: Error | undefined): void {
    if (this.closed) return;
    this.closed = true;
    this.subscriptions.forEach((subscription) => subscription.dispose());
    const waiting = [...this.pending.values()];
    this.pending = new Map();
    waiting.forEach((request) => {
      request.timer.dispose();
      request.reject(new ConnectionClosedError(error ? `The connection closed: ${error.message}` : undefined));
    });
    const listeners = this.closeListeners;
    this.closeListeners = [];
    listeners.forEach((listener) => listener(error));
  }
}
