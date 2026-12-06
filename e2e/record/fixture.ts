import * as fs from 'node:fs';
import * as path from 'node:path';

/**
 * A recorded exchange between a real agent and its backend, as the recorder writes it: one JSON object per line of a
 * `.jsonl` fixture, secrets already removed (scrub.ts). The hub replays fixtures through `/net` (services/hub/net/replay.ts).
 */
export interface Exchange {
  readonly seq: number;
  /** When the request arrived (ISO 8601) and how long the whole response took. */
  readonly time: string;
  readonly durationMs: number;
  readonly request: RecordedRequest;
  readonly response: RecordedResponse;
}

export interface RecordedRequest {
  readonly method: string;
  /** The URL the agent meant: `https://<host><path>?<query>`. */
  readonly url: string;
  readonly headers: Readonly<Record<string, string>>;
  readonly body?: RecordedBody;
}

export interface RecordedResponse {
  readonly status: number;
  readonly headers: Readonly<Record<string, string>>;
  /** A server-sent event stream, event by event; otherwise the body. */
  readonly events?: readonly RecordedEvent[];
  readonly body?: RecordedBody;
  /** A WebSocket session (status 101): its messages both ways, in order. */
  readonly messages?: readonly RecordedMessage[];
}

/** A WebSocket message: who sent it, and its text (often JSON), or only its size where it was too large to keep. */
export interface RecordedMessage {
  readonly from: 'agent' | 'backend';
  readonly text?: string;
  readonly base64?: string;
  readonly omittedBytes?: number;
}

/**
 * A body by its content: parsed JSON, text, base64 bytes, or only its size where its bytes could not be scrubbed (a
 * binary protocol's telemetry, an avatar) and so were not kept.
 */
export type RecordedBody =
  | { readonly json: unknown }
  | { readonly text: string }
  | { readonly base64: string }
  | { readonly omittedBytes: number };

/** One server-sent event: its name (none for a data-only event) and its data as sent (often JSON, `[DONE]` at the end). */
export interface RecordedEvent {
  readonly event?: string;
  readonly data: string;
}

/** The exchanges of a fixture, in the order they were recorded. */
export function readFixture(file: string): Exchange[] {
  return fs.readFileSync(file, 'utf8').split(/\r?\n/).filter((line) => line.trim().length > 0)
    .map((line, index) => {
      try {
        return JSON.parse(line) as Exchange;
      } catch (error) {
        throw new Error(`${file}:${index + 1} is not a recorded exchange: ${(error as Error).message}`);
      }
    });
}

export function appendExchange(file: string, exchange: Exchange): void {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.appendFileSync(file, `${JSON.stringify(exchange)}\n`);
}

/** Splits a server-sent event stream into its events (`event:` and `data:` lines; a blank line ends an event). */
export function parseSse(text: string): RecordedEvent[] {
  const events: RecordedEvent[] = [];
  for (const block of text.replace(/\r\n/g, '\n').split('\n\n')) {
    let event: string | undefined;
    const data: string[] = [];
    for (const line of block.split('\n')) {
      if (line.startsWith('event:')) event = line.slice(6).trim();
      else if (line.startsWith('data:')) data.push(line.slice(5).replace(/^ /, ''));
    }
    if (data.length > 0) events.push(event ? { event, data: data.join('\n') } : { data: data.join('\n') });
  }
  return events;
}

/**
 * A body as recorded, from its bytes and content type. Text needs valid UTF-8 without control characters: a binary
 * answer sent as text/plain (a protobuf log reply) stays bytes.
 */
export function bodyOf(bytes: Buffer, contentType: string | undefined): RecordedBody | undefined {
  if (bytes.length === 0) return undefined;

  const type = (contentType ?? '').toLowerCase();
  const text = textOf(bytes);
  if (text !== undefined && type.includes('json')) {
    try {
      return { json: JSON.parse(text) };
    } catch {
      return { text };
    }
  }
  if (text !== undefined && (type.startsWith('text/') || type.includes('x-www-form-urlencoded') || type.includes('xml'))) {
    return { text };
  }
  return { base64: bytes.toString('base64') };
}

const STRICT_UTF8 = new TextDecoder('utf-8', { fatal: true });
// Control characters other than tab, line feed and carriage return.
const CONTROL = new RegExp('[' + String.fromCharCode(0) + '-' + String.fromCharCode(8) + String.fromCharCode(11)
  + String.fromCharCode(12) + String.fromCharCode(14) + '-' + String.fromCharCode(31) + ']');

function textOf(bytes: Buffer): string | undefined {
  try {
    const text = STRICT_UTF8.decode(bytes);
    return CONTROL.test(text) ? undefined : text;
  } catch {
    return undefined;
  }
}
