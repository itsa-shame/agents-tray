import * as crypto from 'node:crypto';
import type { Backends } from './backends';
import { hints, json, type NetRequest, type NetRoute } from './types';

/**
 * OpenAI's side of Codex: the Responses API for a ChatGPT sign-in (`chatgpt.com/backend-api/codex/responses`) and for an
 * API key (`api.openai.com/v1/responses`), streamed, with the `x-codex-{primary,secondary}-*` limit headers; the usage
 * (`/backend-api/wham/usage`), the analytics events (`/backend-api/codex/analytics-events/events`), the OTLP metrics
 * (`ab.chatgpt.com/otlp/v1/metrics`) and the update check on GitHub (`api.github.com/repos/openai/codex/releases/latest`).
 */
export function openAiRoutes(backends: () => Backends): NetRoute {
  return (request: NetRequest) => {
    const { host, path, method } = request;
    if (method === 'POST' && ((host === 'chatgpt.com' && path === '/backend-api/codex/responses') ||
      (host === 'api.openai.com' && path === '/v1/responses'))) {
      return responses(request, backends());
    }
    if (host === 'chatgpt.com' && method === 'GET' && path === '/backend-api/wham/usage') return usage(backends());
    if (host === 'chatgpt.com' && method === 'POST' && path === '/backend-api/codex/analytics-events/events') return json({});
    if (host === 'ab.chatgpt.com' && method === 'POST' && path === '/otlp/v1/metrics') return json({});
    if (host === 'api.github.com' && method === 'GET' && path === '/repos/openai/codex/releases/latest') {
      const version = backends().codex.latestVersion;
      return json({ tag_name: `rust-v${version}`, name: version, html_url: `https://github.com/openai/codex/releases/tag/rust-v${version}` });
    }
    return null;
  };
}

function responses(request: NetRequest, backends: Backends) {
  const { reply, tokens } = hints(request, 1500);
  const id = `resp_${crypto.randomBytes(12).toString('hex')}`;
  const { primary, secondary, planType } = backends.codex;
  return {
    kind: 'sse' as const,
    status: 200,
    headers: {
      'x-codex-primary-used-percent': String(primary.usedPercent),
      'x-codex-primary-window-minutes': String(primary.windowMinutes),
      'x-codex-primary-reset-at': String(primary.resetsAt),
      'x-codex-secondary-used-percent': String(secondary.usedPercent),
      'x-codex-secondary-window-minutes': String(secondary.windowMinutes),
      'x-codex-secondary-reset-at': String(secondary.resetsAt),
    },
    events: [
      { event: 'response.created', data: { type: 'response.created', response: { id, status: 'in_progress' } } },
      {
        event: 'codex.rate_limits',
        data: {
          type: 'codex.rate_limits', plan_type: planType,
          rate_limits: {
            primary: { used_percent: primary.usedPercent, window_minutes: primary.windowMinutes, reset_at: primary.resetsAt },
            secondary: { used_percent: secondary.usedPercent, window_minutes: secondary.windowMinutes,
              reset_at: secondary.resetsAt },
          },
        },
      },
      { event: 'response.output_text.delta', data: { type: 'response.output_text.delta', delta: reply } },
      {
        event: 'response.completed',
        data: {
          type: 'response.completed',
          response: { id, status: 'completed',
            usage: { input_tokens: Math.max(0, tokens - 20), output_tokens: 20, total_tokens: tokens } },
        },
      },
    ],
  };
}

function usage(backends: Backends) {
  const { primary, secondary, planType } = backends.codex;
  return json({
    plan_type: planType,
    rate_limit: {
      primary_window: { used_percent: primary.usedPercent, limit_window_seconds: primary.windowMinutes * 60,
        reset_at: primary.resetsAt },
      secondary_window: { used_percent: secondary.usedPercent, limit_window_seconds: secondary.windowMinutes * 60,
        reset_at: secondary.resetsAt },
    },
  });
}
