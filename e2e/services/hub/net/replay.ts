import { type Exchange, readFixture, type RecordedBody } from '../../../record/fixture';
import type { NetReply, NetRequest, NetRoute } from './types';

/**
 * Replays recorded exchanges (record/fixture.ts) through `/net`: a request gets the next recorded response for its
 * method, host and path (the query is ignored), the last one again once they are used up; anything not recorded falls
 * through to the next route. The response keeps its status, headers (the limit headers too) and body; a stream is sent
 * event by event as recorded.
 */
export function replayRoute(exchanges: readonly Exchange[]): NetRoute {
  const queues = new Map<string, Exchange[]>();
  for (const exchange of exchanges) {
    const key = keyOf(exchange.request.method, new URL(exchange.request.url));
    queues.set(key, [...(queues.get(key) ?? []), exchange]);
  }
  const served = new Map<string, number>();

  return (request: NetRequest) => {
    const key = `${request.method} ${request.host}${request.path}`;
    const queue = queues.get(key);
    if (!queue) return null;

    const index = served.get(key) ?? 0;
    served.set(key, index + 1);
    return replyOf(queue[Math.min(index, queue.length - 1)]);
  };
}

/** The route of a fixture file. */
export function replayFile(file: string): NetRoute {
  return replayRoute(readFixture(file));
}

function keyOf(method: string, url: URL): string {
  return `${method.toUpperCase()} ${url.host.toLowerCase()}${url.pathname}`;
}

function replyOf(exchange: Exchange): NetReply {
  const { status, headers, events, body } = exchange.response;
  const { 'content-type': contentType, ...rest } = headers;
  if (events) {
    return { kind: 'sse', status, headers: rest, events: events.map((event) => ({ event: event.event, data: event.data, raw: true })) };
  }
  return bodyReply(status, contentType, rest, body);
}

function bodyReply(status: number, contentType: string | undefined, headers: Record<string, string>,
  body: RecordedBody | undefined): NetReply {
  if (!body) return { kind: 'text', status, body: '', contentType, headers };
  if ('json' in body) return { kind: 'json', status, body: body.json, headers };
  if ('text' in body) return { kind: 'text', status, body: body.text, contentType, headers };
  if ('omittedBytes' in body) return { kind: 'bytes', status, body: Buffer.alloc(0), contentType, headers };
  return { kind: 'bytes', status, body: Buffer.from(body.base64, 'base64'), contentType, headers };
}
