import type { Backends } from './backends';
import { hints, json, type NetRequest, type NetRoute } from './types';

/**
 * Google's side of the Antigravity CLI: the Code Assist service (`cloudcode-pa.googleapis.com/v1internal:…` —
 * loadCodeAssist, streamGenerateContent, retrieveUserQuota) and Clearcut's log intake for its usage statistics
 * (`play.googleapis.com/log`), and the sign-in's code exchange (`oauth2.googleapis.com/token`). Its updater's manifest
 * is an install source (installs.ts).
 */
export function googleRoutes(backends: () => Backends): NetRoute {
  return (request: NetRequest) => {
    const { host, path, method } = request;
    if (host === 'cloudcode-pa.googleapis.com' && method === 'POST') {
      if (path === '/v1internal:loadCodeAssist') {
        return json({ currentTier: { id: backends().agy.tier, name: 'Gemini Code Assist' },
          cloudaicompanionProject: 'emulated-project' });
      }
      if (path === '/v1internal:streamGenerateContent') return stream(request);
      if (path === '/v1internal:retrieveUserQuota') {
        return json({ buckets: backends().agy.quota.map((bucket) => ({ ...bucket, tokenType: 'REQUESTS' })) });
      }
    }
    if (host === 'play.googleapis.com' && method === 'POST' && path === '/log') return json({ nextRequestWaitMillis: '10000' });
    if (host === 'oauth2.googleapis.com' && method === 'POST' && path === '/token') {
      return json({
        access_token: `ya29.emulated-${Date.now().toString(36)}`,
        refresh_token: `1//emulated-${Date.now().toString(36)}`,
        token_type: 'Bearer',
        expires_in: 3599,
        scope: 'openid email profile',
      });
    }
    return null;
  };
}

function stream(request: NetRequest) {
  const { reply, tokens } = hints(request, 1500);
  const model = (request.body as { model?: string } | null)?.model ?? 'gemini-3-pro';
  return {
    kind: 'sse' as const,
    status: 200,
    events: [{
      data: {
        response: {
          candidates: [{ content: { role: 'model', parts: [{ text: reply }] }, finishReason: 'STOP' }],
          usageMetadata: { promptTokenCount: tokens, candidatesTokenCount: 10, totalTokenCount: tokens + 10 },
          modelVersion: model,
        },
      },
    }],
  };
}
