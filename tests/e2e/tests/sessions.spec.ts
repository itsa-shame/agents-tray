import * as path from 'node:path';
import { Card } from '../lib/card';
import { generalSettings } from '../lib/db';
import { netBodies, netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import { waitForLog } from '../lib/logs';
import { isWindows } from '../lib/paths';
import { DOWNLOADS, runArguments } from '../lib/platform';
import { readStatusRecord } from '../lib/records';
import { finishedClaudeSession, isAlive, killQuietly, workFolder } from '../lib/sessions';

interface TerminalRequest {
  readonly terminal: string;
  readonly folder: string;
  readonly program: string;
  readonly arguments: readonly string[];
}

test.describe('Claude Code', () => {
  test.use({ agents: ['claude'] });

  test('SES-01: a Claude session started from the card shows working, then idle with its context; CLI-02: the status line saves its record', async ({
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
      DOWNLOADS.claudeBuild('2.1.0'),
    ]);

    await app.tray.activate();
    const card = await app.waitForWindow('card');
    await card.byId('card-new-agent').click();

    // The terminal got the app's command line, and the CLI it ran started claude in the default folder.
    const claude = await hub.waitForAgent('claude');
    const [terminal] = hub.sink('terminal').map((record) => record.body as TerminalRequest);
    expect(path.basename(terminal.program)).toMatch(/^agents-tray-cli(\.exe)?$/);
    expect(terminal.arguments).toEqual(runArguments(sandbox.home, '--account', 'main'));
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

  test('SES-18: Stop asks first; then the agent ends with every process it started, its shell command\'s too', async ({
    app, hub, sandbox,
  }) => {
    const card = await Card.open(app);
    await card.newAgent.click();
    const claude = await hub.waitForAgent('claude');
    const row = card.window.byId(`session:${claude.info.sessionId}`);
    const shown = await row.waitFor({ state: 'visible', timeoutMs: 20_000 });
    const title = shown?.model?.['Row.Title'] as string;

    // A long `!` command: a shell under the agent and a program under the shell.
    const command = await claude.send({ type: 'shell', seconds: 900 });
    const processes = [claude.info.pid, command.shellPid as number, command.programPid as number];
    try {
      expect(processes.filter(isAlive)).toEqual(processes);

      // Step 1: the question, then Cancel: the session runs on.
      await row.hover();
      await row.byId('stop').click();
      const question = await app.dialogs.waitFor();
      expect(question).toEqual({
        dialog: 'confirm',
        title: 'Stop session?',
        message: `“${title}” will be terminated together with its tools. Unsaved work in it is lost.`,
        buttons: ['Stop', 'Cancel'],
      });
      await app.dialogs.answer('Cancel');
      await expect.poll(() => app.client.journal.filter((entry) => entry.kind === 'dialog' && entry.action === 'answered')
        .length).toBe(1);
      expect(processes.filter(isAlive)).toEqual(processes);
      expect((await row.query())?.visible).toBe(true);

      // Step 2: Stop ends the agent, the shell and the program; the row leaves.
      await row.hover();
      await row.byId('stop').click();
      await app.dialogs.waitFor();
      await app.dialogs.answer('Stop');
      await expect.poll(() => processes.filter(isAlive), { timeout: 15_000 }).toEqual([]);
      await row.waitFor({ state: 'detached', timeoutMs: 15_000 });
      const line = await waitForLog(sandbox, 'app', `stop: terminated pid ${claude.info.pid} `);
      const counts = new RegExp(`\\(${claude.info.sessionId}\\) and (\\d+) of (\\d+) processes it started`).exec(line);
      expect(counts, line).not.toBeNull();
      // At least the shell and its program (Windows adds the console host of the program).
      expect(Number(counts![2])).toBeGreaterThanOrEqual(2);
    } finally {
      killQuietly(processes);
    }
  });

  test('SES-23: Resume runs claude --resume in the session\'s own folder, on the default subscription; the last folder stays', async ({
    app, hub, sandbox,
  }) => {
    const siteB = workFolder(sandbox, 'site-b');
    const sessionId = await finishedClaudeSession(sandbox, hub, siteB, 'Site B checkout');
    const lastFolder = generalSettings(sandbox)?.last_folder ?? null;

    const card = await Card.open(app);
    const recent = card.window.byId(`recent:${sessionId}`);
    await recent.waitFor({ state: 'visible', timeoutMs: 20_000 });
    await recent.byId('resume').click();

    // A terminal in site-b runs the CLI, which resumes that session with claude on the main subscription.
    const resumed = await hub.nthAgent('claude', 1);
    expect(resumed.info.sessionId).toBe(sessionId);
    expect(resumed.info.args).toEqual(['--resume', sessionId]);
    expect(path.resolve(resumed.info.cwd ?? '')).toBe(path.resolve(siteB));
    expect(resumed.info.account).toBe('main');
    const terminal = hub.sink('terminal').map((record) => record.body as TerminalRequest).at(-1)!;
    expect(path.resolve(terminal.folder)).toBe(path.resolve(siteB));

    // It moves from Recent to the running sessions; the folder new agents start in is not changed.
    await card.window.byId(`session:${sessionId}`).waitFor({ state: 'visible', timeoutMs: 20_000 });
    await recent.waitFor({ state: 'detached', timeoutMs: 20_000 });
    expect(generalSettings(sandbox)?.last_folder ?? null).toBe(lastFolder);
  });
});
