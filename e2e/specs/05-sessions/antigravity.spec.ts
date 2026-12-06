import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { netBodies, netCalls } from '../../helpers/net';
import { DOWNLOADS } from '../../helpers/platform';
import { readAgyRecords } from '../../helpers/status-records';

const ROW_TIMEOUT_MS = 20_000;

type ClearcutBatch = Array<{ log_event: Array<{ source_extension_json: string }> }>;

test.describe('Sessions: the Antigravity CLI', () => {
  test.use({ agents: ['agy'] });

  test('SES-09 · an agy session started from its tile shows working, then idle with its context',
    cases('SES-09', 'CARD-04', 'CLI-07'), async ({ card, hub, sandbox }) => {
      await test.step('installed the way its install script does it', async () => {
        // Script → the updater's manifest → the build on Google's storage.
        expect(netCalls(hub).slice(0, 3)).toEqual([
          DOWNLOADS.installScript('agy'),
          DOWNLOADS.agyManifest(),
          DOWNLOADS.agyBuild('1.5.18'),
        ]);
      });

      const agy = await test.step('CARD-04: New agent starts the selected tile\'s agent', async () => {
        await card.open();
        await card.newAgentOn('antigravity');
        const agent = await hub.waitForAgent('agy');
        expect(agent.info.version).toBe('1.5.18');
        return agent;
      });

      // The status line told the app about the session as it started (its conversation, folder and process).
      const row = card.session(agy.info.sessionId!);
      await test.step('SES-09: the row goes working, then idle with its title and context', async () => {
        await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
        agy.post({ type: 'prompt', text: 'Refactor the parser', reply: 'Done.', workMs: 6_000, contextTokens: 524_288,
          title: 'Parser refactor' });
        await row.waitFor({ match: { 'model.Row.Working': true }, timeoutMs: 15_000 });
        const idle = await row.waitFor({
          match: { 'model.Row.Working': false, 'model.Row.Title': 'Parser refactor', 'model.Row.HasPercent': true },
          timeoutMs: ROW_TIMEOUT_MS,
        });
        expect(idle?.model?.['Row.PercentText']).toBe('50%');
      });

      await test.step('CLI-07: the status line saved the session\'s record', async () => {
        // Saved by the status line on its own, possibly a moment after the row went idle.
        await expect.poll(() => readAgyRecords(sandbox)).toEqual([
          expect.objectContaining({ conversationId: agy.info.sessionId, title: 'Parser refactor' }),
        ]);
      });

      await test.step('Code Assist for the plan, the turn and the quota; the usage statistics to Clearcut', async () => {
        expect(netCalls(hub, 'cloudcode-pa.googleapis.com')).toEqual([
          'POST cloudcode-pa.googleapis.com/v1internal:loadCodeAssist',
          'POST cloudcode-pa.googleapis.com/v1internal:streamGenerateContent',
          'POST cloudcode-pa.googleapis.com/v1internal:retrieveUserQuota',
        ]);
        const logged = netBodies<ClearcutBatch>(hub, 'play.googleapis.com', '/log')
          .flatMap((batch) => batch[0].log_event.map((event) => JSON.parse(event.source_extension_json).event_name));
        expect(logged).toEqual(['agy_cli_session_start', 'agy_cli_api_response']);
      });

      await agy.send({ type: 'exit' });
      await row.waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
    });
});
