import * as fs from 'node:fs';
import { netBodies, netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import { isWindows } from '../lib/paths';

test.describe('Codex', () => {
  test.use({ agents: ['codex'] });

  test('SES: a Codex session started from its tile shows working, then idle with its context and limits', async ({
    app, hub,
  }) => {
    // Installed the way its standalone installer does it: script → latest channel → checksums → the package.
    const script = isWindows ? 'ps1' : 'sh';
    expect(netCalls(hub).slice(0, 5)).toEqual([
      `GET chatgpt.com/codex/install.${script}`,
      `GET releases.openai.com/codex/install.${script}`,
      'GET releases.openai.com/codex/channels/latest',
      'GET releases.openai.com/codex/releases/0.172.0/codex-package_SHA256SUMS',
      `GET releases.openai.com/codex/releases/0.172.0/codex-package-${isWindows
        ? 'x86_64-pc-windows-msvc' : 'x86_64-unknown-linux-musl'}.tar.gz`,
    ]);

    await app.tray.activate();
    const card = await app.waitForWindow('card');
    await card.byId('tile:codex').click();
    await card.byId('card-new-agent').click();

    const codex = await hub.waitForAgent('codex');
    expect(codex.info.version).toBe('0.172.0');
    // Before the first prompt Codex has no rollout: the app shows the process with its folder.
    await card.byId(`session:codex-${codex.info.pid}`).waitFor({ state: 'visible', timeoutMs: 20_000 });

    hub.backends.codex.primary.usedPercent = 37;
    codex.post({ type: 'prompt', text: 'Fix the tests', reply: 'Fixed.', workMs: 6_000, contextTokens: 129_200 });
    const row = card.byId(`session:${codex.info.sessionId}`);
    await row.waitFor({ match: { 'model.Row.Working': true }, timeoutMs: 15_000 });
    const idle = await row.waitFor({
      match: { 'model.Row.Working': false, 'model.Row.Title': 'Fix the tests', 'model.Row.HasPercent': true },
      timeoutMs: 20_000,
    });
    expect(idle?.model?.['Row.PercentText']).toBe('50%');

    // The turn went to the ChatGPT backend's Responses API; analytics and metrics where Codex sends them.
    const [request] = netBodies<{ model: string; stream: boolean }>(hub, 'chatgpt.com', '/backend-api/codex/responses');
    expect(request).toMatchObject({ stream: true });
    expect(netCalls(hub, 'chatgpt.com')).toContain('POST chatgpt.com/backend-api/codex/analytics-events/events');
    expect(netCalls(hub, 'ab.chatgpt.com')).toEqual(['POST ab.chatgpt.com/otlp/v1/metrics']);

    // The rollout carries the backend's limits, which the app reads for the subscription.
    const done = codex.events.find((event) => event.type === 'done' && typeof event.rollout === 'string');
    const lines = fs.readFileSync(done!.rollout as string, 'utf8').trim().split('\n').map((line) => JSON.parse(line));
    const tokens = lines.find((line) => line.payload?.type === 'token_count');
    expect(tokens.payload.rate_limits).toMatchObject({ limit_id: 'codex', primary: { used_percent: 37, window_minutes: 300 } });

    await codex.send({ type: 'exit' });
    await row.waitFor({ state: 'detached', timeoutMs: 20_000 });
  });
});
