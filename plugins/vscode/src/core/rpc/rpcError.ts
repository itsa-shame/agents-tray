/** JSON-RPC error codes of the backend's channel (docs/protocol/README.md, "Errors"). */
export const RpcCodes = {
  refused: -32000,
  parseError: -32700,
  invalidRequest: -32600,
  methodNotFound: -32601,
  invalidParams: -32602,
  internalError: -32603,
} as const;

/** `data.kind` of a refused call that names something the other end does not know (e.g. a protocol version). */
export const INVALID_ARGUMENT_KIND = 'invalidArgument';

/** An error answer: sent for a request that failed here, or received for one the other end failed. */
export class RpcError extends Error {
  constructor(
    readonly code: number,
    message: string,
    readonly data?: unknown,
  ) {
    super(message);
    this.name = 'RpcError';
  }

  /** `data.kind` when the error carries one. */
  get kind(): string | undefined {
    const data = this.data;
    return typeof data === 'object' && data !== null && 'kind' in data && typeof data.kind === 'string'
      ? data.kind
      : undefined;
  }
}

/** The connection ended before the answer came. */
export class ConnectionClosedError extends Error {
  constructor(message = 'The connection closed.') {
    super(message);
    this.name = 'ConnectionClosedError';
  }
}

/** The answer did not come in time. */
export class RpcTimeoutError extends Error {
  constructor(method: string, ms: number) {
    super(`${method} was not answered within ${ms} ms.`);
    this.name = 'RpcTimeoutError';
  }
}
