import { RpcCodes } from './rpcError';

export type RpcId = number | string;

export interface RpcErrorBody {
  readonly code: number;
  readonly message: string;
  readonly data?: unknown;
}

/** One line read from the channel, sorted out. */
export type Incoming =
  | { readonly kind: 'request'; readonly id: RpcId; readonly method: string; readonly params: unknown }
  | { readonly kind: 'notification'; readonly method: string; readonly params: unknown }
  | { readonly kind: 'result'; readonly id: RpcId | null; readonly result: unknown }
  | { readonly kind: 'error'; readonly id: RpcId | null; readonly error: RpcErrorBody }
  | { readonly kind: 'invalid'; readonly id: RpcId | null; readonly code: number; readonly message: string };

type Fields = Readonly<Record<string, unknown>>;

function idOf(fields: Fields): RpcId | null | undefined {
  const id = fields.id;
  if (id === null) return null;
  return typeof id === 'number' || typeof id === 'string' ? id : undefined;
}

function errorBody(value: unknown): RpcErrorBody {
  if (typeof value !== 'object' || value === null) return { code: RpcCodes.internalError, message: String(value) };
  const fields = value as Fields;
  return {
    code: typeof fields.code === 'number' ? fields.code : RpcCodes.internalError,
    message: typeof fields.message === 'string' ? fields.message : 'An error without a message.',
    data: fields.data,
  };
}

/** Reads one line as a JSON-RPC 2.0 message: a request, a notification, an answer, or something invalid. */
export function classify(line: string): Incoming {
  let value: unknown;
  try {
    value = JSON.parse(line);
  } catch {
    return { kind: 'invalid', id: null, code: RpcCodes.parseError, message: 'The line is not JSON.' };
  }
  if (typeof value !== 'object' || value === null || Array.isArray(value)) {
    return { kind: 'invalid', id: null, code: RpcCodes.invalidRequest, message: 'The message is not an object.' };
  }

  const fields = value as Fields;
  const id = idOf(fields);
  if (typeof fields.method === 'string') {
    if (!('id' in fields)) return { kind: 'notification', method: fields.method, params: fields.params };
    if (id !== undefined && id !== null) return { kind: 'request', id, method: fields.method, params: fields.params };
    return { kind: 'invalid', id: null, code: RpcCodes.invalidRequest, message: 'The request has no usable id.' };
  }
  if (id !== undefined && 'error' in fields) return { kind: 'error', id, error: errorBody(fields.error) };
  if (id !== undefined && 'result' in fields) return { kind: 'result', id, result: fields.result };
  return { kind: 'invalid', id: id ?? null, code: RpcCodes.invalidRequest, message: 'The message is not a request.' };
}

export function requestMessage(id: number, method: string, params: unknown): object {
  return params === undefined ? { jsonrpc: '2.0', id, method } : { jsonrpc: '2.0', id, method, params };
}

export function notificationMessage(method: string, params: unknown): object {
  return params === undefined ? { jsonrpc: '2.0', method } : { jsonrpc: '2.0', method, params };
}

export function resultMessage(id: RpcId, result: unknown): object {
  return { jsonrpc: '2.0', id, result: result === undefined ? null : result };
}

export function errorMessage(id: RpcId | null, error: RpcErrorBody): object {
  const body = error.data === undefined ? { code: error.code, message: error.message } : error;
  return { jsonrpc: '2.0', id, error: body };
}
