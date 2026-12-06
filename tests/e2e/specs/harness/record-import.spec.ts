import * as fs from 'node:fs';
import * as zlib from 'node:zlib';
import { expect, test } from '../../fixtures';
import { harness } from '../../helpers/cases';
import { readFixture } from '../../record/fixture';
import { importRaw } from '../../record/import';
import { REDACTED } from '../../record/scrub';

const TOKEN = 'sk-ant-oat01-AbCdEfGhIjKlMnOpQrStUvWxYz0123456789';
const ACCOUNT = '11111111-2222-4333-8444-555555555555';

type Pairs = Array<[string, string]>;

function rawHttp(time: string, url: string, requestHeaders: Pairs, requestBody: Buffer, status: number,
  responseHeaders: Pairs, responseBody: Buffer): string {
  return JSON.stringify({
    kind: 'http', time,
    request: { method: 'POST', url, headers: requestHeaders, body: requestBody.toString('base64') },
    response: { status, headers: responseHeaders, body: responseBody.toString('base64') },
  });
}

/** A body as Burp stores a streamed answer it does not strip: chunk sizes kept. */
function chunked(bytes: Buffer): Buffer {
  const half = Math.ceil(bytes.length / 2);
  const chunk = (part: Buffer) => Buffer.concat([Buffer.from(`${part.length.toString(16)}\r\n`), part, Buffer.from('\r\n')]);
  return Buffer.concat([chunk(bytes.subarray(0, half)), chunk(bytes.subarray(half)), Buffer.from('0\r\n\r\n')]);
}

/** The extension's raw lines for one session: out of order, as the history poller and the WebSocket close write them. */
function rawSession(): string[] {
  const stream = [
    `event: message_start\ndata: ${JSON.stringify({ type: 'message_start', message: { id: 'msg_01' } })}\n\n`,
    `event: content_block_delta\ndata: ${JSON.stringify({ type: 'content_block_delta', delta: { text: 'ready' } })}\n\n`,
    `event: message_stop\ndata: ${JSON.stringify({ type: 'message_stop' })}\n\n`,
  ].join('');
  const json: Pairs = [['content-type', 'application/json']];
  return [
    rawHttp('2026-01-01T00:00:03Z', 'https://api.anthropic.com/v1/messages?beta=true',
      [['Authorization', `Bearer ${TOKEN}`], ...json], Buffer.from('{"model":"claude-haiku"}'), 200,
      [['Content-Type', 'text/event-stream'], ['Content-Encoding', 'gzip'], ['Transfer-Encoding', 'chunked'],
        ['anthropic-ratelimit-unified-5h-utilization', '0.57']],
      chunked(zlib.gzipSync(Buffer.from(stream)))),
    rawHttp('2026-01-01T00:00:01Z', 'https://api.anthropic.com/api/oauth/account/settings', json, Buffer.alloc(0), 200,
      json, Buffer.from(JSON.stringify({ display_name: 'Person', tools: { [`${ACCOUNT}:userInfo-abc`]: true }, count: 3 }))),
    rawHttp('2026-01-01T00:00:02Z', 'https://api.anthropic.com/api/eval/sdk-key', json,
      Buffer.from(JSON.stringify({ attributes: { subscriptionType: 'max', subscriptionCreatedAt: 1_749_543_373_456 } })), 200,
      json, Buffer.from('{}')),
    rawHttp('2026-01-01T00:00:04Z', 'https://play.googleapis.com/log', [], Buffer.alloc(0), 200,
      [['content-type', 'text/plain']], Buffer.from([0x0a, 0x02, 0x08, 0x10, 0x00, 0xff])),
    rawHttp('2026-01-01T00:00:05Z', 'https://chatgpt.com/backend-api/codex/responses', [], Buffer.alloc(0), 101, [], Buffer.alloc(0)),
    JSON.stringify({
      kind: 'websocket', time: '2026-01-01T00:00:05Z',
      request: { method: 'GET', url: 'https://chatgpt.com/backend-api/codex/responses',
        headers: [['chatgpt-account-id', ACCOUNT]], body: '' },
      messages: [
        { from: 'agent', text: JSON.stringify({ type: 'response.create', instructions: 'x'.repeat(40_000) }) },
        { from: 'backend', text: JSON.stringify({ type: 'response.output_text.delta', delta: 'ready' }) },
      ],
    }),
  ];
}

test.describe('Record mode: importing a Burp recording', harness('record mode: the Burp importer'), () => {
  test('raw lines become a scrubbed fixture: ordered, decoded, account data and secrets removed', ({}, testInfo) => {
    const raw = testInfo.outputPath('raw.jsonl');
    const fixture = testInfo.outputPath('fixture.jsonl');
    fs.writeFileSync(raw, `${rawSession().join('\n')}\n`);

    expect(importRaw(raw, fixture, { home: '/home/person' })).toBe(5);
    const exchanges = readFixture(fixture);
    expect(exchanges.map((exchange) => new URL(exchange.request.url).pathname)).toEqual([
      '/api/oauth/account/settings', '/api/eval/sdk-key', '/v1/messages', '/log', '/backend-api/codex/responses']);
    const [settings, flags, turn, log, socket] = exchanges;

    // Account answers keep their structure and numbers; strings and keys that are data go.
    expect(settings.response.body).toEqual({ json: { display_name: REDACTED, tools: { '<key 1>': true }, count: 3 } });
    expect(flags.request.body).toEqual({ json: { attributes: { subscriptionType: REDACTED, subscriptionCreatedAt: 0 } } });

    // The stream: chunk sizes removed, gzip undone, events parsed; the limit headers stay, the token goes.
    expect(turn.request.headers.authorization).toBe(REDACTED);
    expect(turn.response.headers['anthropic-ratelimit-unified-5h-utilization']).toBe('0.57');
    expect(turn.response.events?.map((event) => event.event)).toEqual(['message_start', 'content_block_delta', 'message_stop']);
    expect(turn.response.events?.[1].data).toContain('"ready"');

    // A binary answer sent as text keeps only its size; the upgrade travels with its WebSocket session.
    expect(log.response.body).toEqual({ omittedBytes: 6 });
    expect(socket.response.status).toBe(101);
    expect(socket.request.headers['chatgpt-account-id']).toBe(REDACTED);
    expect(socket.response.messages?.[0]).toEqual({ from: 'agent', omittedBytes: expect.any(Number) });
    expect(socket.response.messages?.[1].text).toContain('"ready"');
  });
});
