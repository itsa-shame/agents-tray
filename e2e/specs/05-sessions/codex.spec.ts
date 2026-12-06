import * as fs from 'node:fs';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { netBodies, netCalls } from '../../helpers/net';
import { isWindows } from '../../helpers/paths';
import { DOWNLOADS } from '../../helpers/platform';

const ROW_TIMEOUT_MS = 20_000;

test.describe('Sessions: Codex', () => {
  test.use({ agents: ['codex'] });

  test('SES-06 · a Codex session started from its tile shows working, then idle with its context and limits',
    cases('SES-06'), async ({ card, hub }) => {
      await test.step('installed the way its standalone installer does it', async () => {
        // Script → latest channel → checksums → the package.
        const script = isWindows ? 'ps1' : 'sh';
        expect(netCalls(hub).slice(0, 5)).toEqual([
          `GET chatgpt.com/codex/install.${script}`,
          `GET releases.openai.com/codex/install.${script}`,
          'GET releases.openai.com/codex/channels/latest',
          'GET releases.openai.com/codex/releases/0.172.0/codex-package_SHA256SUMS',
          DOWNLOADS.codexPackage('0.172.0'),
        ]);
      });

      await card.open();
      await card.newAgentOn('codex');
      const codex = await hub.waitForAgent('codex');
      expect(codex.info.version).toBe('0.172.0');
      // Before the first prompt Codex has no rollout: the app shows the process with its folder.
      await card.session(`codex-${codex.info.pid}`).waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });

      const row = card.session(codex.info.sessionId!);
      await test.step('the row goes working, then idle with its title and context', async () => {
        hub.backends.codex.primary.usedPercent = 37;
        codex.post({ type: 'prompt', text: 'Fix the tests', reply: 'Fixed.', workMs: 6_000, contextTokens: 129_200 });
        await row.waitFor({ match: { 'model.Row.Working': true }, timeoutMs: 15_000 });
        const idle = await row.waitFor({
          match: { 'model.Row.Working': false, 'model.Row.Title': 'Fix the tests', 'model.Row.HasPercent': true },
          timeoutMs: ROW_TIMEOUT_MS,
        });
        expect(idle?.model?.['Row.PercentText']).toBe('50%');
      });

      await test.step('the turn went to the Responses API; analytics and metrics where Codex sends them', async () => {
        const [request] = netBodies<{ model: string; stream: boolean }>(hub, 'chatgpt.com', '/backend-api/codex/responses');
        expect(request).toMatchObject({ stream: true });
        expect(netCalls(hub, 'chatgpt.com')).toContain('POST chatgpt.com/backend-api/codex/analytics-events/events');
        expect(netCalls(hub, 'ab.chatgpt.com')).toEqual(['POST ab.chatgpt.com/otlp/v1/metrics']);
      });

      await test.step('the rollout carries the backend\'s limits, which the app reads for the subscription', async () => {
        const done = codex.events.find((event) => event.type === 'done' && typeof event.rollout === 'string');
        const lines = fs.readFileSync(done!.rollout as string, 'utf8').trim().split('\n').map((line) => JSON.parse(line));
        const tokens = lines.find((line) => line.payload?.type === 'token_count');
        expect(tokens.payload.rate_limits).toMatchObject({ limit_id: 'codex', primary: { used_percent: 37, window_minutes: 300 } });
      });

      await codex.send({ type: 'exit' });
      await row.waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
    });
});
