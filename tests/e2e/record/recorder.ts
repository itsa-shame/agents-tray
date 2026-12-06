import * as http from 'node:http';
import * as https from 'node:https';
import type { AddressInfo } from 'node:net';
import { appendExchange, bodyOf, type Exchange, parseSse, type RecordedBody } from './fixture';
import { HOP_HEADERS, scrubData, scrubHeaders, scrubJson, scrubText, type ScrubOptions } from './scrub';

/** The backends a real agent is pointed at through its base-URL setting; anything else is refused (no open proxy). */
export const RECORDED_HOSTS = [
  'api.anthropic.com', 'chatgpt.com', 'api.openai.com', 'cloudcode-pa.googleapis.com',
  'generativelanguage.googleapis.com',
];

export interface RecorderOptions {
  /** The fixture the exchanges are appended to (`.jsonl`). */
  readonly out: string;
  readonly hosts?: readonly string[];
  /** Where a host's requests really go (tests: a local server); `https://<host>` otherwise. */
  readonly upstreams?: Readonly<Record<string, string>>;
  readonly scrub?: ScrubOptions;
}

/**
 * Record mode (docs/testing/harness): a reverse proxy on 127.0.0.1 that a real agent uses as its backend's base URL —
 * `http://127.0.0.1:<port>/<host>/<path>` goes to `https://<host>/<path>`. The response streams back to the agent as it
 * comes (an SSE turn stays a stream); once it ends, the exchange is scrubbed and appended to the fixture. Never in CI:
 * the agent talks to the real service with the person's own sign-in.
 */
export class Recorder {
  private server: http.Server | null = null;
  private seq = 0;

  constructor(private readonly options: RecorderOptions) {}

  /** Starts listening; the base URL agents are given. */
  async start(port = 0): Promise<string> {
    const server = http.createServer((request, response) => {
      this.handle(request, response).catch((error: Error) => {
        if (!response.headersSent) response.writeHead(502, { 'content-type': 'text/plain' });
        response.end(`recorder: ${error.message}`);
      });
    });
    await new Promise<void>((resolve) => server.listen(port, '127.0.0.1', resolve));
    this.server = server;
    return `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
  }

  async stop(): Promise<void> {
    const server = this.server;
    this.server = null;
    if (server) await new Promise<void>((resolve) => server.close(() => resolve()));
  }

  /** How many exchanges were written. */
  get recorded(): number {
    return this.seq;
  }

  private async handle(request: http.IncomingMessage, response: http.ServerResponse): Promise<void> {
    const started = Date.now();
    const match = /^\/([^/]+)(\/.*)?$/.exec(request.url ?? '/');
    const host = match?.[1].toLowerCase() ?? '';
    if (!(this.options.hosts ?? RECORDED_HOSTS).includes(host)) {
      response.writeHead(403, { 'content-type': 'text/plain' });
      response.end(`recorder: ${host || '(no host)'} is not a recorded backend`);
      return;
    }

    const rest = match?.[2] ?? '/';
    const body = await readAll(request);
    const upstream = new URL(rest, this.options.upstreams?.[host] ?? `https://${host}`);
    const headers = forwardedHeaders(request.headers, upstream.host, body.length);
    const { status, upstreamHeaders, bytes } = await this.forward(request.method ?? 'GET', upstream, headers, body,
      response);

    const scrub = this.options.scrub ?? {};
    const contentType = upstreamHeaders['content-type'];
    const exchange: Exchange = {
      seq: ++this.seq,
      time: new Date(started).toISOString(),
      durationMs: Date.now() - started,
      request: {
        method: request.method ?? 'GET',
        url: scrubText(`https://${host}${rest}`, scrub),
        headers: scrubHeaders(request.headers, scrub),
        body: scrubBody(bodyOf(body, request.headers['content-type']), scrub),
      },
      response: typeof contentType === 'string' && contentType.includes('text/event-stream')
        ? {
          status,
          headers: scrubHeaders(upstreamHeaders, scrub),
          events: parseSse(bytes.toString('utf8')).map((event) => ({ ...event, data: scrubData(event.data, scrub) })),
        }
        : {
          status,
          headers: scrubHeaders(upstreamHeaders, scrub),
          body: scrubBody(bodyOf(bytes, typeof contentType === 'string' ? contentType : undefined), scrub),
        },
    };
    appendExchange(this.options.out, exchange);
  }

  /** Sends the request on and streams the answer back to the agent; resolves with all of it once it ended. */
  private forward(method: string, url: URL, headers: http.OutgoingHttpHeaders, body: Buffer,
    response: http.ServerResponse): Promise<{ status: number; upstreamHeaders: http.IncomingHttpHeaders; bytes: Buffer }> {
    return new Promise((resolve, reject) => {
      const client = url.protocol === 'https:' ? https : http;
      const outgoing = client.request(url, { method, headers }, (incoming) => {
        const status = incoming.statusCode ?? 502;
        const passed = Object.fromEntries(Object.entries(incoming.headers)
          .filter(([name]) => !HOP_HEADERS.has(name.toLowerCase())));
        response.writeHead(status, passed);
        const chunks: Buffer[] = [];
        incoming.on('data', (chunk: Buffer) => {
          chunks.push(chunk);
          response.write(chunk);
        });
        incoming.on('end', () => {
          response.end();
          resolve({ status, upstreamHeaders: incoming.headers, bytes: Buffer.concat(chunks) });
        });
        incoming.on('error', reject);
      });
      outgoing.on('error', reject);
      outgoing.end(body);
    });
  }
}

/** The agent's headers for the real host: its own host, and plain bodies (no compression) so they can be read. */
function forwardedHeaders(headers: http.IncomingHttpHeaders, host: string, length: number): http.OutgoingHttpHeaders {
  const forwarded: http.OutgoingHttpHeaders = {};
  for (const [name, value] of Object.entries(headers)) {
    if (value !== undefined && !HOP_HEADERS.has(name.toLowerCase())) forwarded[name] = value;
  }
  forwarded.host = host;
  forwarded['accept-encoding'] = 'identity';
  if (length > 0) forwarded['content-length'] = String(length);
  return forwarded;
}

function scrubBody(body: RecordedBody | undefined, options: ScrubOptions): RecordedBody | undefined {
  if (!body) return undefined;
  if ('json' in body) return { json: scrubJson(body.json, options) };
  if ('text' in body) return { text: scrubText(body.text, options) };
  return body;
}

function readAll(stream: http.IncomingMessage): Promise<Buffer> {
  return new Promise((resolve, reject) => {
    const chunks: Buffer[] = [];
    stream.on('data', (chunk: Buffer) => chunks.push(chunk));
    stream.on('end', () => resolve(Buffer.concat(chunks)));
    stream.on('error', reject);
  });
}
