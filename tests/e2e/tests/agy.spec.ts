import { netBodies, netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import { DOWNLOADS } from '../lib/platform';
import { readAgyRecords } from '../lib/records';

test.describe('Antigravity CLI', () => {
  test.use({ agents: ['agy'] });

  test('SES-09: an agy session started from its tile shows working, then idle with its context; CARD-04: New agent starts the selected tile\'s agent; CLI-07: the status line saves its record', async ({
    app, hub, sandbox,
  }) => {
    // Installed the way its install script does it: script → the updater's manifest → the build on Google's storage.
    expect(netCalls(hub).slice(0, 3)).toEqual([
      DOWNLOADS.installScript('agy'),
      DOWNLOADS.agyManifest(),
      DOWNLOADS.agyBuild('1.5.18'),
    ]);

    await app.tray.activate();
    const card = await app.waitForWindow('card');
    await card.byId('tile:antigravity').click();
    await card.byId('card-new-agent').click();

    const agy = await hub.waitForAgent('agy');
    expect(agy.info.version).toBe('1.5.18');
    // The status line told the app about the session as it started (its conversation, folder and process).
    const row = card.byId(`session:${agy.info.sessionId}`);
    await row.waitFor({ state: 'visible', timeoutMs: 20_000 });

    agy.post({ type: 'prompt', text: 'Refactor the parser', reply: 'Done.', workMs: 6_000, contextTokens: 524_288,
      title: 'Parser refactor' });
    await row.waitFor({ match: { 'model.Row.Working': true }, timeoutMs: 15_000 });
    const idle = await row.waitFor({
      match: { 'model.Row.Working': false, 'model.Row.Title': 'Parser refactor', 'model.Row.HasPercent': true },
      timeoutMs: 20_000,
    });
    expect(idle?.model?.['Row.PercentText']).toBe('50%');
    expect(readAgyRecords(sandbox)).toEqual([
      expect.objectContaining({ conversationId: agy.info.sessionId, title: 'Parser refactor' }),
    ]);

    // Code Assist for the plan, the turn and the quota; the usage statistics to Clearcut; the updater's manifest.
    const calls = netCalls(hub, 'cloudcode-pa.googleapis.com');
    expect(calls).toEqual([
      'POST cloudcode-pa.googleapis.com/v1internal:loadCodeAssist',
      'POST cloudcode-pa.googleapis.com/v1internal:streamGenerateContent',
      'POST cloudcode-pa.googleapis.com/v1internal:retrieveUserQuota',
    ]);
    const logged = netBodies<Array<{ log_event: Array<{ source_extension_json: string }> }>>(hub, 'play.googleapis.com', '/log')
      .flatMap((batch) => batch[0].log_event.map((event) => JSON.parse(event.source_extension_json).event_name));
    expect(logged).toEqual(['agy_cli_session_start', 'agy_cli_api_response']);

    await agy.send({ type: 'exit' });
    await row.waitFor({ state: 'detached', timeoutMs: 20_000 });
  });
});
