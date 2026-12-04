import * as path from 'node:path';
import { netBodies, netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import { isWindows } from '../lib/paths';
import { readStatusRecord } from '../lib/records';

interface TerminalRequest {
  readonly terminal: string;
  readonly folder: string;
  readonly program: string;
  readonly arguments: readonly string[];
}

test.describe('Claude Code', () => {
  test.use({ agents: ['claude'] });

  test('SES: a Claude session started from the card shows working, then idle with its context', async ({
    app, hub, sandbox,
  }) => {
    // Installed the way its native installer does it: script → bootstrap → latest version → manifest → binary →
    // `claude install`.
    const script = isWindows ? 'ps1' : 'sh';
    expect(netCalls(hub).slice(0, 5)).toEqual([
      `GET claude.ai/install.${script}`,
      `GET downloads.claude.ai/claude-code-releases/bootstrap.${script}`,
      'GET downloads.claude.ai/claude-code-releases/latest',
      'GET downloads.claude.ai/claude-code-releases/2.1.0/manifest.json',
      `GET downloads.claude.ai/claude-code-releases/2.1.0/${isWindows ? 'win32-x64/claude.exe' : 'linux-x64/claude'}`,
    ]);

    await app.tray.activate();
    const card = await app.waitForWindow('card');
    await card.byId('card-new-agent').click();

    // The terminal got the app's command line, and the CLI it ran started claude in the default folder.
    const claude = await hub.waitForAgent('claude');
    const [terminal] = hub.sink('terminal').map((record) => record.body as TerminalRequest);
    expect(path.basename(terminal.program)).toMatch(/^agents-tray-cli(\.exe)?$/);
    expect(terminal.arguments).toEqual(['run', '--account', 'main']);
    expect(path.resolve(terminal.folder)).toBe(path.resolve(sandbox.home));
    expect(path.resolve(claude.info.cwd ?? '')).toBe(path.resolve(sandbox.home));
    expect(claude.info.account).toBe('main');
    expect(claude.info.version).toBe('2.1.0');

    const row = card.byId(`session:${claude.info.sessionId}`);
    await row.waitFor({ state: 'visible', timeoutMs: 20_000 });

    hub.backends.claude.fiveHour.utilization = 0.42;
    claude.post({ type: 'prompt', text: 'Explain the build', reply: 'It builds.', workMs: 6_000, contextTokens: 80_000,
      title: 'Explaining the build' });
    await row.waitFor({ match: { 'model.Row.Working': true }, timeoutMs: 15_000 });
    const idle = await row.waitFor({
      match: { 'model.Row.Working': false, 'model.Row.Title': 'Explaining the build', 'model.Row.HasPercent': true },
      timeoutMs: 20_000,
    });
    expect(idle?.model?.['Row.PercentText']).toBe('40%');

    // The turn went to the Messages API; the telemetry went where Claude Code sends it.
    const [message] = netBodies<{ model: string; stream: boolean; messages: Array<{ content: string }> }>(
      hub, 'api.anthropic.com', '/v1/messages');
    expect(message).toMatchObject({ model: 'claude-sonnet-4-5', stream: true, messages: [{ content: 'Explain the build' }] });
    const events = netBodies<{ events: Array<{ event_data: { event_name: string } }> }>(
      hub, 'api.anthropic.com', '/api/event_logging/v2/batch').flatMap((batch) => batch.events);
    expect(events.map((event) => event.event_data.event_name)).toEqual(['tengu_init', 'tengu_api_success']);
    expect(netCalls(hub, 'http-intake.logs.us5.datadoghq.com')).toHaveLength(2);

    // The status line ran the real CLI, which saved the session's record with the backend's limits.
    const record = readStatusRecord(sandbox, claude.info.sessionId!);
    expect(record).toMatchObject({ sessionId: claude.info.sessionId, accountId: 'main', contextPercent: 40 });
    expect(record?.fiveHour).toMatchObject({ usedPercentage: 42 });

    await claude.send({ type: 'exit' });
    await row.waitFor({ state: 'detached', timeoutMs: 20_000 });
  });
});
