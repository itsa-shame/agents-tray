import type * as http from 'node:http';
import { anthropicRoutes } from './backends/anthropic';
import type { Backends } from './backends/state';
import { googleRoutes } from './backends/google';
import { openAiRoutes } from './backends/openai';
import type { NetReply, NetRequest, NetRoute } from './types';

/**
 * The hub's copy of the internet: `<hub>/net/<host><path>` is answered by the first backend route that knows that host
 * and path; anything else is a 404 (still recorded), so an unexpected call shows up in the test's records.
 */
export class NetRouter {
  private readonly builtIn: NetRoute[];

  /** @param extra Routes asked first, read on every request (the hub adds install sources after it starts). */
  constructor(backends: () => Backends, private readonly extra: readonly NetRoute[] = []) {
    this.builtIn = [anthropicRoutes(backends), openAiRoutes(backends), googleRoutes(backends)];
  }

  /** Splits `/net/<host>/<rest>` into the request a backend sees; null when the path is not under /net. */
  static parse(url: URL, method: string, headers: http.IncomingHttpHeaders, body: unknown): NetRequest | null {
    const match = /^\/net\/([^/]+)(\/.*)?$/.exec(url.pathname);
    if (!match) return null;

    return { method, host: match[1].toLowerCase(), path: match[2] ?? '/', query: url.searchParams, headers, body };
  }

  async answer(request: NetRequest, response: http.ServerResponse, hubUrl: string): Promise<void> {
    for (const route of [...this.extra, ...this.builtIn]) {
      const reply = await route(request);
      if (reply) return write(response, reply, hubUrl);
    }
    write(response, { kind: 'json', status: 404,
      body: { error: `no emulated backend for ${request.method} https://${request.host}${request.path}` } }, hubUrl);
  }
}

function write(response: http.ServerResponse, reply: NetReply, hubUrl: string): void {
  switch (reply.kind) {
    case 'redirect':
      response.writeHead(reply.status, { location: reply.location.replace(/^https:\/\//, `${hubUrl}net/`) });
      response.end();
      return;
    case 'json':
      response.writeHead(reply.status, { 'content-type': 'application/json', ...reply.headers });
      response.end(JSON.stringify(reply.body));
      return;
    case 'text':
      response.writeHead(reply.status, { 'content-type': reply.contentType ?? 'text/plain', ...reply.headers });
      response.end(reply.body);
      return;
    case 'bytes':
      response.writeHead(reply.status, {
        'content-type': reply.contentType ?? 'application/octet-stream', ...reply.headers,
        'content-length': String(reply.body.length),
      });
      response.end(reply.body);
      return;
    case 'sse':
      response.writeHead(reply.status, { 'content-type': 'text/event-stream', 'cache-control': 'no-cache', ...reply.headers });
      for (const event of reply.events) {
        if (event.event) response.write(`event: ${event.event}\n`);
        const data = event.raw && typeof event.data === 'string' ? event.data : JSON.stringify(event.data);
        response.write(`data: ${data.split('\n').join('\ndata: ')}\n\n`);
      }
      response.end();
  }
}
