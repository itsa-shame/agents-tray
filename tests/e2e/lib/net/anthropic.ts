import * as crypto from 'node:crypto';
import type { Backends } from './backends';
import { hints, json, type NetRequest, type NetRoute } from './types';

/**
 * Anthropic's side of Claude Code: the Messages API (`api.anthropic.com/v1/messages`, streamed, with the unified
 * limiter's `anthropic-ratelimit-unified-*` headers), the first-party event logging
 * (`api.anthropic.com/api/event_logging/v2/batch`), the subscription usage (`/api/oauth/usage`), Datadog's log intake
 * (`http-intake.logs.us5.datadoghq.com/api/v2/logs`), and `claude setup-token`'s code exchange
 * (`platform.claude.com/v1/oauth/token`), which answers a long-lived subscription token.
 */
export function anthropicRoutes(backends: () => Backends): NetRoute {
  return (request: NetRequest) => {
    if (request.host === 'api.anthropic.com') {
      if (request.method === 'POST' && request.path === '/v1/messages') return messages(request, backends());
      if (request.method === 'POST' && request.path === '/api/event_logging/v2/batch') return json({});
      if (request.method === 'GET' && request.path === '/api/oauth/usage') return usage(backends());
    }
    if (request.host === 'http-intake.logs.us5.datadoghq.com' && request.path === '/api/v2/logs') return json({}, 202);
    if (request.host === 'platform.claude.com' && request.method === 'POST' && request.path === '/v1/oauth/token') {
      return json({
        token_type: 'Bearer',
        access_token: `sk-ant-oat01-${crypto.randomBytes(60).toString('base64url')}`,
        expires_in: 31_536_000,
        scope: 'user:inference',
      });
    }
    return null;
  };
}

function messages(request: NetRequest, backends: Backends) {
  const { reply, tokens } = hints(request, 1500);
  const body = request.body as { model?: string } | null;
  const model = body?.model ?? 'claude-sonnet-4-5';
  const fresh = Math.min(tokens, 3);
  const created = Math.floor((tokens - fresh) / 10);
  const id = `msg_${crypto.randomBytes(12).toString('hex')}`;
  const { fiveHour, sevenDay } = backends.claude;
  return {
    kind: 'sse' as const,
    status: 200,
    headers: {
      'request-id': `req_${crypto.randomBytes(12).toString('hex')}`,
      'anthropic-ratelimit-unified-status': 'allowed',
      'anthropic-ratelimit-unified-representative-claim': 'five_hour',
      'anthropic-ratelimit-unified-5h-utilization': String(fiveHour.utilization),
      'anthropic-ratelimit-unified-5h-reset': String(fiveHour.resetsAt),
      'anthropic-ratelimit-unified-7d-utilization': String(sevenDay.utilization),
      'anthropic-ratelimit-unified-7d-reset': String(sevenDay.resetsAt),
      'anthropic-ratelimit-unified-reset': String(fiveHour.resetsAt),
    },
    events: [
      {
        event: 'message_start',
        data: {
          type: 'message_start',
          message: {
            id, type: 'message', role: 'assistant', model, content: [],
            usage: { input_tokens: fresh, cache_creation_input_tokens: created,
              cache_read_input_tokens: tokens - fresh - created, output_tokens: 1 },
          },
        },
      },
      { event: 'content_block_start', data: { type: 'content_block_start', index: 0, content_block: { type: 'text', text: '' } } },
      { event: 'content_block_delta', data: { type: 'content_block_delta', index: 0, delta: { type: 'text_delta', text: reply } } },
      { event: 'content_block_stop', data: { type: 'content_block_stop', index: 0 } },
      { event: 'message_delta', data: { type: 'message_delta', delta: { stop_reason: 'end_turn' }, usage: { output_tokens: 12 } } },
      { event: 'message_stop', data: { type: 'message_stop' } },
    ],
  };
}

function usage(backends: Backends) {
  const { fiveHour, sevenDay } = backends.claude;
  return json({
    five_hour: { utilization: fiveHour.utilization * 100, resets_at: new Date(fiveHour.resetsAt * 1000).toISOString() },
    seven_day: { utilization: sevenDay.utilization * 100, resets_at: new Date(sevenDay.resetsAt * 1000).toISOString() },
  });
}
