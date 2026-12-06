import * as fs from 'node:fs';
import * as os from 'node:os';
import * as zlib from 'node:zlib';
import { appendExchange, bodyOf, type Exchange, parseSse, type RecordedBody, type RecordedMessage } from './fixture';
import { machineNames, REDACTED, redactStrings, scrubData, scrubHeaders, scrubJson, scrubText, type ScrubOptions } from './scrub';

/**
 * `node .build/record/import.js <raw.jsonl> <fixture.jsonl> [--home <path>] [--extra <value>]… [--max-body <n>]
 * [--keep-raw]`: turns a
 * raw recording of the Burp extension (record/burp, credentials inside) into a fixture (record/fixture.ts) with
 * secrets and personal details removed (record/scrub.ts), then deletes the raw file. Run it on the machine that
 * recorded, so the raw file never leaves it: its home folder (`--home`, this one's by default), user name and host
 * name are removed, with any `--extra` value.
 */

/** A line of the extension's raw file. */
interface RawRequest {
  readonly method: string;
  readonly url: string;
  readonly headers: ReadonlyArray<[string, string]>;
  readonly body: string;
}

type RawLine =
  | { readonly kind: 'http'; readonly time: string; readonly request: RawRequest;
    readonly response: { readonly status: number; readonly headers: ReadonlyArray<[string, string]>; readonly body: string } }
  | { readonly kind: 'websocket'; readonly time: string; readonly request: RawRequest;
    readonly messages: ReadonlyArray<{ readonly from: 'agent' | 'backend'; readonly text?: string; readonly base64?: string }> };

/**
 * Answers that describe the account — the profile, its settings, the connectors, plugins and skills it has added —
 * keep their structure and numbers; every string in them is redacted.
 */
const ACCOUNT_URLS = [
  /^https:\/\/www\.googleapis\.com\/oauth2\//,
  /^https:\/\/api\.anthropic\.com\/api\/oauth\//,
  /^https:\/\/api\.anthropic\.com\/api\/claude_cli\/bootstrap/,
  /^https:\/\/api\.anthropic\.com\/v1\/mcp_servers/,
  /^https:\/\/mcp-proxy\.anthropic\.com\//,
  /^https:\/\/chatgpt\.com\/backend-api\/(wham\/accounts|wham\/settings|me\b|accounts|ps\/)/,
  /^https:\/\/[a-z-]*cloudcode-pa\.googleapis\.com\/v1internal:(fetchUserInfo|loadCodeAssist)/,
  /^https:\/\/aicode\.googleapis\.com\/v1alpha:fetchLicenses/,
];

/** Requests that describe the account (the attributes feature flags are evaluated for: plan, tier, dates): every value is redacted. */
const ACCOUNT_REQUEST_URLS = [/^https:\/\/api\.anthropic\.com\/api\/eval\//];

/**
 * Bodies and WebSocket messages above this size keep only their size: model lists, flag sets, telemetry batches, the
 * system prompt. Replays need the small answers (a turn, the limits), not those.
 */
export const MAX_BODY = 32 * 1024;

export function importRaw(rawFile: string, fixture: string, scrub: ScrubOptions, maxBody = MAX_BODY): number {
  const lines = fs.readFileSync(rawFile, 'utf8').split(/\r?\n/).filter((line) => line.trim().length > 0);
  fs.rmSync(fixture, { force: true });
  // The upgrade (101) is also in the HTTP history; the websocket line carries it with the session.
  const raws = lines.map((line) => JSON.parse(line) as RawLine)
    .filter((raw) => raw.kind !== 'http' || raw.response.status !== 101)
    .map((raw, index) => ({ raw, index }))
    .sort((a, b) => a.raw.time.localeCompare(b.raw.time) || a.index - b.index);
  raws.forEach(({ raw }, index) => appendExchange(fixture, exchangeOf(raw, index + 1, scrub, maxBody)));
  return raws.length;
}

function exchangeOf(raw: RawLine, seq: number, scrub: ScrubOptions, maxBody: number): Exchange {
  const requestBytes = decoded(Buffer.from(raw.request.body, 'base64'), raw.request.headers);
  const requestBody = requestBytes.length > maxBody ? { omittedBytes: requestBytes.length }
    : bodyOf(requestBytes, header(raw.request.headers, 'content-type'));
  const accountRequest = ACCOUNT_REQUEST_URLS.some((pattern) => pattern.test(raw.request.url));
  const request = {
    method: raw.request.method,
    url: scrubText(raw.request.url, scrub),
    headers: scrubHeaders(headerRecord(raw.request.headers), scrub),
    body: accountRequest && requestBody && 'json' in requestBody
      ? { json: redactStrings(requestBody.json, true) } : scrubBody(requestBody, scrub),
  };
  if (raw.kind === 'websocket') {
    return {
      seq, time: raw.time, durationMs: 0, request,
      response: { status: 101, headers: {}, messages: raw.messages.map((message) => messageOf(message, scrub, maxBody)) },
    };
  }

  const contentType = header(raw.response.headers, 'content-type');
  const bytes = decoded(Buffer.from(raw.response.body, 'base64'), raw.response.headers);
  const headers = scrubHeaders(headerRecord(raw.response.headers), scrub);
  const account = ACCOUNT_URLS.some((pattern) => pattern.test(raw.request.url));
  if (account && bytes.length > maxBody) {
    return { seq, time: raw.time, durationMs: 0, request,
      response: { status: raw.response.status, headers, body: { omittedBytes: bytes.length } } };
  }
  if (contentType?.includes('text/event-stream')) {
    return {
      seq, time: raw.time, durationMs: 0, request,
      response: { status: raw.response.status, headers,
        events: parseSse(bytes.toString('utf8'))
          .map((event) => ({ ...event, data: account ? redactData(event.data) : scrubData(event.data, scrub) })) },
    };
  }
  const body = bytes.length > maxBody ? { omittedBytes: bytes.length } : bodyOf(bytes, contentType);
  return {
    seq, time: raw.time, durationMs: 0, request,
    response: { status: raw.response.status, headers,
      body: account && body && 'json' in body ? { json: redactStrings(body.json) } : scrubBody(body, scrub) },
  };
}

/** An event's data from an account answer: JSON with every string redacted; anything else entirely. */
function redactData(data: string): string {
  try {
    return JSON.stringify(redactStrings(JSON.parse(data)));
  } catch {
    return REDACTED;
  }
}

function messageOf(message: { from: 'agent' | 'backend'; text?: string; base64?: string }, scrub: ScrubOptions,
  maxBody: number): RecordedMessage {
  const size = message.text !== undefined ? Buffer.byteLength(message.text) : Buffer.from(message.base64 ?? '', 'base64').length;
  if (message.text === undefined || size > maxBody) return { from: message.from, omittedBytes: size };
  return { from: message.from, text: scrubData(message.text, scrub) };
}

/** JSON and text scrubbed; bytes (a binary protocol, an image) not kept, only their size. */
function scrubBody(body: RecordedBody | undefined, scrub: ScrubOptions): RecordedBody | undefined {
  if (!body) return undefined;
  if ('json' in body) return { json: scrubJson(body.json, scrub) };
  if ('text' in body) return { text: scrubText(body.text, scrub) };
  if ('base64' in body) return { omittedBytes: Buffer.from(body.base64, 'base64').length };
  return body;
}

function header(headers: ReadonlyArray<[string, string]>, name: string): string | undefined {
  return headers.find(([key]) => key.toLowerCase() === name)?.[1];
}

/** Duplicate headers joined, as one value per name. */
function headerRecord(headers: ReadonlyArray<[string, string]>): Record<string, string> {
  const record: Record<string, string> = {};
  for (const [name, value] of headers) {
    const key = name.toLowerCase();
    record[key] = record[key] === undefined ? value : `${record[key]}, ${value}`;
  }
  return record;
}

/**
 * A body as its sender meant it: chunk sizes removed (Burp keeps them in a streamed response when it does not strip
 * them), then decompressed by its content-encoding; a stream cut short still gives what arrived.
 */
export function decoded(bytes: Buffer, headers: ReadonlyArray<[string, string]>): Buffer {
  const body = /chunked/i.test(header(headers, 'transfer-encoding') ?? '') ? dechunk(bytes) : bytes;
  const encoding = (header(headers, 'content-encoding') ?? '').trim().toLowerCase();
  if (body.length === 0 || encoding === '' || encoding === 'identity') return body;
  const flush = { finishFlush: zlib.constants.Z_SYNC_FLUSH };
  try {
    if (encoding === 'gzip' || encoding === 'x-gzip') return zlib.gunzipSync(body, flush);
    if (encoding === 'deflate') return zlib.inflateSync(body, flush);
    if (encoding === 'br') return zlib.brotliDecompressSync(body, { finishFlush: zlib.constants.BROTLI_OPERATION_FLUSH });
    if (encoding === 'zstd' && 'zstdDecompressSync' in zlib) {
      return (zlib as unknown as { zstdDecompressSync(data: Buffer): Buffer }).zstdDecompressSync(body);
    }
  } catch (error) {
    throw new Error(`a ${encoding} body could not be decompressed: ${(error as Error).message}`);
  }
  throw new Error(`content-encoding ${encoding} is not supported`);
}

/** A chunked body's data. */
export function dechunk(bytes: Buffer): Buffer {
  const parts: Buffer[] = [];
  let offset = 0;
  while (offset < bytes.length) {
    const lineEnd = bytes.indexOf('\r\n', offset);
    if (lineEnd < 0) return bytes;
    const size = Number.parseInt(bytes.subarray(offset, lineEnd).toString('ascii').split(';')[0].trim(), 16);
    if (!Number.isFinite(size)) return bytes;
    if (size === 0) return Buffer.concat(parts);
    parts.push(bytes.subarray(lineEnd + 2, lineEnd + 2 + size));
    offset = lineEnd + 2 + size + 2;
  }
  return Buffer.concat(parts);
}

function main(): void {
  const args = process.argv.slice(2);
  const [rawFile, fixture] = args.filter((arg, index) => !arg.startsWith('--') && !args[index - 1]?.startsWith('--'));
  if (!rawFile || !fixture) {
    console.error('usage: import.js <raw.jsonl> <fixture.jsonl> [--home <path>] [--extra <value>]… [--max-body <bytes>] [--keep-raw]');
    process.exit(2);
  }
  const values = (name: string) => args.flatMap((arg, index) => (arg === name && args[index + 1] ? [args[index + 1]] : []));
  const limit = values('--max-body')[0];
  const count = importRaw(rawFile, fixture,
    { home: values('--home')[0] ?? os.homedir(), extra: [...machineNames(), ...values('--extra')] },
    limit === undefined ? MAX_BODY : Number(limit));
  if (!args.includes('--keep-raw')) fs.rmSync(rawFile, { force: true });
  console.log(`${count} exchange(s) -> ${fixture}${args.includes('--keep-raw') ? '' : ` (${rawFile} deleted)`}`);
}

if (require.main === module) main();
