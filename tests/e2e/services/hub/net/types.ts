import type * as http from 'node:http';

/** A request that reached the hub's copy of the internet: `<hub>/net/<host><path>`. */
export interface NetRequest {
  readonly method: string;
  readonly host: string;
  /** The path on that host, without the query. */
  readonly path: string;
  readonly query: URLSearchParams;
  readonly headers: http.IncomingHttpHeaders;
  readonly body: unknown;
}

/** What a route answers. */
export type NetReply =
  | { readonly kind: 'json'; readonly status: number; readonly body: unknown; readonly headers?: Record<string, string> }
  | { readonly kind: 'text'; readonly status: number; readonly body: string; readonly contentType?: string;
    readonly headers?: Record<string, string> }
  | { readonly kind: 'bytes'; readonly status: number; readonly body: Buffer; readonly contentType?: string;
    readonly headers?: Record<string, string> }
  /** A redirect to another URL of the internet (`https://…`); the hub sends it as its own copy of that URL. */
  | { readonly kind: 'redirect'; readonly status: 301 | 302 | 307 | 308; readonly location: string }
  | { readonly kind: 'sse'; readonly status: number; readonly events: readonly SseEvent[];
    readonly headers?: Record<string, string> };

export interface SseEvent {
  /** The `event:` name; none for a data-only event. */
  readonly event?: string;
  /** Sent as JSON; with `raw`, a string sent as it is (a recorded stream's `[DONE]`). */
  readonly data: unknown;
  readonly raw?: boolean;
}

/** A route of one backend: the hosts it serves and how it answers; null for "not mine". */
export type NetRoute = (request: NetRequest) => NetReply | null | Promise<NetReply | null>;

export function json(body: unknown, status = 200, headers?: Record<string, string>): NetReply {
  return { kind: 'json', status, body, headers };
}

export function text(body: string, status = 200, contentType = 'text/plain'): NetReply {
  return { kind: 'text', status, body, contentType };
}

export function bytes(body: Buffer, contentType?: string): NetReply {
  return { kind: 'bytes', status: 200, body, contentType };
}

/** A redirect to another URL of the internet (`https://…`), which the hub sends as its own copy of that URL. */
export function redirect(location: string): NetReply {
  return { kind: 'redirect', status: 302, location };
}

/** The reply text and context tokens an emulator asked for in its own headers (EmulatorHints). */
export function hints(request: NetRequest, fallbackTokens: number): { reply: string; tokens: number } {
  const reply = request.headers['x-emulator-reply'];
  const tokens = Number(request.headers['x-emulator-context-tokens']);
  return {
    reply: typeof reply === 'string' ? decodeURIComponent(reply) : 'OK',
    tokens: Number.isFinite(tokens) && tokens >= 0 ? tokens : fallbackTokens,
  };
}
