import * as http from 'node:http';
import type { AddressInfo } from 'node:net';
import * as path from 'node:path';
import { netCalls } from '../../helpers/net';
import { expect, test } from '../../fixtures';
import { harness } from '../../helpers/cases';
import { readStatusRecord } from '../../helpers/status-records';
import { readFixture } from '../../record/fixture';
import { Recorder } from '../../record/recorder';
import { REDACTED, scrubHeaders, scrubJson, scrubText } from '../../record/scrub';

const TOKEN = 'sk-ant-oat01-AbCdEfGhIjKlMnOpQrStUvWxYz0123456789';
const RESET_5H = 1_900_000_000;

/** A turn of the Messages API as Anthropic streams it, with the unified limiter's headers. */
const MESSAGES_STREAM = [
  ['message_start', { type: 'message_start', message: { id: 'msg_01', type: 'message', role: 'assistant',
    model: 'claude-sonnet-4-5', usage: { input_tokens: 12_000, cache_read_input_tokens: 0, output_tokens: 1 } } }],
  ['content_block_start', { type: 'content_block_start', index: 0, content_block: { type: 'text', text: '' } }],
  ['content_block_delta', { type: 'content_block_delta', index: 0, delta: { type: 'text_delta', text: 'Recorded ' } }],
  ['content_block_delta', { type: 'content_block_delta', index: 0, delta: { type: 'text_delta', text: 'reply.' } }],
  ['message_delta', { type: 'message_delta', delta: { stop_reason: 'end_turn' }, usage: { output_tokens: 5 } }],
  ['message_stop', { type: 'message_stop' }],
] as const;

/** A stand-in for api.anthropic.com: the stream above, sent in pieces, and a JSON endpoint. */
async function fakeAnthropic(): Promise<{ url: string; close: () => Promise<void> }> {
  const server = http.createServer((request, response) => {
    request.resume();
    request.on('end', () => {
      if (request.url?.startsWith('/v1/messages')) {
        response.writeHead(200, {
          'content-type': 'text/event-stream', 'request-id': 'req_011',
          'anthropic-organization-id': '11111111-2222-4333-8444-555555555555',
          'anthropic-ratelimit-unified-5h-utilization': '0.57', 'anthropic-ratelimit-unified-5h-reset': String(RESET_5H),
          'anthropic-ratelimit-unified-7d-utilization': '0.12', 'anthropic-ratelimit-unified-7d-reset': String(RESET_5H + 86_400),
        });
        for (const [event, data] of MESSAGES_STREAM) response.write(`event: ${event}\ndata: ${JSON.stringify(data)}\n\n`);
        response.end();
        return;
      }
      response.writeHead(200, { 'content-type': 'application/json' });
      response.end(JSON.stringify({ account: { email_address: 'person@example.org', uuid: 'acct-1' } }));
    });
  });
  await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
  return {
    url: `http://127.0.0.1:${(server.address() as AddressInfo).port}`,
    close: () => new Promise((resolve) => server.close(() => resolve())),
  };
}

/** One Messages API turn through the recorder, as Claude Code sends it with ANTHROPIC_BASE_URL. */
async function recordTurn(fixture: string): Promise<string> {
  const upstream = await fakeAnthropic();
  const recorder = new Recorder({ out: fixture, upstreams: { 'api.anthropic.com': upstream.url },
    scrub: { home: '/home/person' } });
  const base = await recorder.start();
  try {
    const response = await fetch(`${base}/api.anthropic.com/v1/messages?beta=true`, {
      method: 'POST',
      headers: { authorization: `Bearer ${TOKEN}`, 'content-type': 'application/json', 'anthropic-version': '2023-06-01' },
      body: JSON.stringify({ model: 'claude-sonnet-4-5', stream: true, metadata: { user_id: 'user_abc_account_def' },
        messages: [{ role: 'user', content: 'Explain /home/person/site/build.sh' }] }),
    });
    expect(response.status).toBe(200);
    expect(response.headers.get('anthropic-ratelimit-unified-5h-utilization')).toBe('0.57');
    return await response.text();
  } finally {
    await recorder.stop();
    await upstream.close();
  }
}

test.describe('Record mode', harness('record mode: scrubbing, the recorder and replay through /net'), () => {
  test('scrubbing removes credentials, ids, emails and the home folder, and keeps the rest', () => {
    const options = { home: 'C:\\Users\\person', extra: ['person-pc'] };
    expect(scrubHeaders({ Authorization: `Bearer ${TOKEN}`, 'x-api-key': 'k', 'content-length': '12',
      'anthropic-version': '2023-06-01', 'user-agent': 'claude-cli/2.1.0 (person-pc)' }, options)).toEqual({
      authorization: REDACTED, 'x-api-key': REDACTED, 'anthropic-version': '2023-06-01',
      'user-agent': `claude-cli/2.1.0 (${REDACTED})`,
    });
    expect(scrubJson({
      metadata: { user_id: 'user_1' }, refresh_token: 'r', max_tokens: 32_000, tools: [{ name: 'Bash' }],
      messages: [{ content: 'Look at C:\\Users\\person\\site and C:/Users/person/site, mail me at person@example.org' }],
    }, options)).toEqual({
      metadata: { user_id: REDACTED }, refresh_token: REDACTED, max_tokens: 32_000, tools: [{ name: 'Bash' }],
      messages: [{ content: 'Look at <home>\\site and <home>/site, mail me at user@example.com' }],
    });
    expect(scrubText(`token ${TOKEN} and eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.c2ln and ya29.a0AfB_x`, options))
      .toBe('token sk-ant-<redacted> and <jwt> and ya29.<redacted>');
    expect(scrubHeaders({ 'cf-ray': '0123456789abcdef-XXX', 'request-id': 'req_1', server: 'cloudflare' }, options))
      .toEqual({ 'cf-ray': REDACTED, 'request-id': REDACTED, server: 'cloudflare' });
    expect(scrubJson({ safety_identifier: 'user-1', signature: 'c2ln', id: 'msg_0123456789abcdef0123' }, options))
      .toEqual({ safety_identifier: REDACTED, signature: REDACTED, id: 'msg_<redacted>' });
    expect(scrubText(`by user-${'A1b2'.repeat(6)}, state gAAAAA${'x9_-'.repeat(8)}, a user-agent`, options))
      .toBe('by user-<redacted>, state <sealed>, a user-agent');
  });

  test('the recorder streams the answer through and writes the exchange without secrets', async ({}, testInfo) => {
    const fixture = testInfo.outputPath('turn.jsonl');
    const streamed = await recordTurn(fixture);
    expect(streamed).toContain('event: content_block_delta');
    expect(streamed).toContain('"text":"Recorded "');

    const [exchange] = readFixture(fixture);
    expect(exchange.request).toMatchObject({ method: 'POST', url: 'https://api.anthropic.com/v1/messages?beta=true' });
    expect(exchange.request.headers.authorization).toBe(REDACTED);
    expect(exchange.request.body).toEqual({ json: {
      model: 'claude-sonnet-4-5', stream: true, metadata: { user_id: REDACTED },
      messages: [{ role: 'user', content: 'Explain <home>/site/build.sh' }],
    } });
    expect(exchange.response.status).toBe(200);
    expect(exchange.response.headers['anthropic-organization-id']).toBe(REDACTED);
    expect(exchange.response.headers['anthropic-ratelimit-unified-5h-utilization']).toBe('0.57');
    expect(exchange.response.events?.map((event) => event.event)).toEqual(MESSAGES_STREAM.map(([event]) => event));
    expect(JSON.stringify(exchange)).not.toContain(TOKEN);

    // Only the recorded backends are served: no open proxy.
    const recorder = new Recorder({ out: testInfo.outputPath('none.jsonl') });
    const base = await recorder.start();
    try {
      expect((await fetch(`${base}/example.com/`)).status).toBe(403);
    } finally {
      await recorder.stop();
    }
  });

  test.describe('replay', () => {
    test.use({ agents: ['claude'] });

    test('a recorded exchange replays through /net: the agent gets the recorded turn and its limits', async ({
      card, hub, sandbox,
    }, testInfo) => {
      const fixture = testInfo.outputPath('turn.jsonl');
      await recordTurn(fixture);
      hub.replay(fixture);

      await card.open();
      await card.newAgent.click();
      const claude = await hub.waitForAgent('claude');
      const done = await claude.send({ type: 'prompt', text: 'Explain the build', reply: 'not this one' });
      expect(done.reply).toBe('Recorded reply.');
      expect(netCalls(hub, 'api.anthropic.com')).toContain('POST api.anthropic.com/v1/messages');

      // The recorded limit headers reached the status line, which the app's CLI saved for the session.
      await expect.poll(() => (readStatusRecord(sandbox, claude.info.sessionId!)?.fiveHour as { usedPercentage?: number } | undefined)
        ?.usedPercentage).toBe(57);
      await claude.send({ type: 'exit' });
    });

    test('a live recording of Claude Code (recorded/claude.jsonl) replays: its turn and its weekly limit', async ({
      card, hub, sandbox,
    }) => {
      const fixture = path.join(__dirname, '..', '..', 'recorded', 'claude.jsonl');
      const turn = readFixture(fixture).find((exchange) => exchange.request.url.includes('/v1/messages'))!;
      const weekly = Number(turn.response.headers['anthropic-ratelimit-unified-7d-utilization']);
      hub.replay(fixture);

      await card.open();
      await card.newAgent.click();
      const claude = await hub.waitForAgent('claude');
      const done = await claude.send({ type: 'prompt', text: 'Reply with exactly one word: ready', reply: 'not this one' });
      expect(done.reply).toBe('ready');

      await expect.poll(() => (readStatusRecord(sandbox, claude.info.sessionId!)?.sevenDay as { usedPercentage?: number } | undefined)
        ?.usedPercentage).toBe(Math.round(weekly * 1000) / 10);
      await claude.send({ type: 'exit' });
    });
  });
});
