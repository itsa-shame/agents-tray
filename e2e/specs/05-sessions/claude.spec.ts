import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { lastFolder } from '../../helpers/db';
import { waitForLog } from '../../helpers/logs';
import { netBodies, netCalls } from '../../helpers/net';
import { isWindows } from '../../helpers/paths';
import { DOWNLOADS } from '../../helpers/platform';
import { isAlive, killQuietly } from '../../helpers/process';
import { readStatusRecord } from '../../helpers/status-records';
import { finishedClaudeSession } from '../../services/agents/sessions';
import { CLIENT } from '../../services/clients';
import { workFolder } from '../../services/sandbox/sandbox';

const ROW_TIMEOUT_MS = 20_000;

interface MessagesRequest {
  readonly model: string;
  readonly stream: boolean;
  readonly messages: ReadonlyArray<{ content: string }>;
}

interface EventBatch {
  readonly events: ReadonlyArray<{ event_data: { event_name: string } }>;
}

test.describe('Sessions: Claude Code', () => {
  test.use({ agents: ['claude'] });

  test('SES-01 · a Claude session started from the card shows working, then idle with its context; the status line saves its record',
    cases('SES-01', 'CLI-02'), async ({ card, hub, sandbox }) => {
      await test.step('installed the way its native installer does it', async () => {
        // Script → bootstrap → latest version → manifest → binary → `claude install`.
        const script = isWindows ? 'ps1' : 'sh';
        expect(netCalls(hub).slice(0, 5)).toEqual([
          `GET claude.ai/install.${script}`,
          `GET downloads.claude.ai/claude-code-releases/bootstrap.${script}`,
          'GET downloads.claude.ai/claude-code-releases/latest',
          'GET downloads.claude.ai/claude-code-releases/2.1.0/manifest.json',
          DOWNLOADS.claudeBuild('2.1.0'),
        ]);
      });

      const claude = await test.step('SES-01: New agent: the terminal runs the CLI, which starts claude', async () => {
        await card.open();
        await card.newAgent.click();
        const agent = await hub.waitForAgent('claude');
        const [terminal] = hub.terminalRequests();
        expect(path.basename(terminal.program)).toMatch(/^agents-toolkit-cli(\.exe)?$/);
        expect(terminal.arguments).toEqual(CLIENT.runArguments(sandbox.home, '--account', 'main'));
        expect(path.resolve(terminal.folder)).toBe(path.resolve(sandbox.home));
        expect(path.resolve(agent.info.cwd ?? '')).toBe(path.resolve(sandbox.home));
        expect(agent.info.account).toBe('main');
        expect(agent.info.version).toBe('2.1.0');
        return agent;
      });

      const row = card.session(claude.info.sessionId!);
      await test.step('SES-01: the row goes working, then idle with its title and context', async () => {
        await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
        hub.backends.claude.fiveHour.utilization = 0.42;
        claude.post({ type: 'prompt', text: 'Explain the build', reply: 'It builds.', workMs: 6_000, contextTokens: 80_000,
          title: 'Explaining the build' });
        await row.waitFor({ match: { 'model.Row.Working': true }, timeoutMs: 15_000 });
        const idle = await row.waitFor({
          match: { 'model.Row.Working': false, 'model.Row.Title': 'Explaining the build', 'model.Row.HasPercent': true },
          timeoutMs: ROW_TIMEOUT_MS,
        });
        expect(idle?.model?.['Row.PercentText']).toBe('40%');
      });

      await test.step('the turn went to the Messages API; no telemetry leaves, as the tray starts agents by default', async () => {
        const [message] = netBodies<MessagesRequest>(hub, 'api.anthropic.com', '/v1/messages');
        expect(message).toMatchObject({ model: 'claude-sonnet-4-5', stream: true, messages: [{ content: 'Explain the build' }] });
        const events = netBodies<EventBatch>(hub, 'api.anthropic.com', '/api/event_logging/v2/batch')
          .flatMap((batch) => batch.events);
        // Settings › Configurations turns Claude Code's usage telemetry and error reports off unless unticked.
        expect(claude.info.env).toMatchObject({ DISABLE_TELEMETRY: '1', DISABLE_ERROR_REPORTING: '1' });
        expect(events).toEqual([]);
        expect(netCalls(hub, 'http-intake.logs.us5.datadoghq.com')).toHaveLength(0);
      });

      await test.step('CLI-02: the status line ran the real CLI, which saved the record with the backend\'s limits', async () => {
        // The status line runs after the turn, on its own: the record may land a moment after the row went idle.
        await expect.poll(() => readStatusRecord(sandbox, claude.info.sessionId!))
          .toMatchObject({ sessionId: claude.info.sessionId, accountId: 'main', contextPercent: 40 });
        expect(readStatusRecord(sandbox, claude.info.sessionId!)?.fiveHour).toMatchObject({ usedPercentage: 42 });
      });

      await claude.send({ type: 'exit' });
      await row.waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
    });

  test('SES-18 · Stop asks first; then the agent ends with every process it started, its shell command\'s too',
    cases('SES-18'), async ({ app, card, hub, sandbox }) => {
      await card.open();
      await card.newAgent.click();
      const claude = await hub.waitForAgent('claude');
      const row = card.session(claude.info.sessionId!);
      const shown = await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
      const title = shown?.model?.['Row.Title'] as string;

      // A long `!` command: a shell under the agent and a program under the shell.
      const command = await claude.send({ type: 'shell', seconds: 900 });
      const processes = [claude.info.pid, command.shellPid as number, command.programPid as number];
      try {
        expect(processes.filter(isAlive)).toEqual(processes);

        await test.step('Step 1: the question, then Cancel: the session runs on', async () => {
          await row.hover();
          await row.byId('stop').click();
          expect(await app.dialogs.waitFor()).toEqual({
            dialog: 'confirm',
            title: 'Stop session?',
            message: `“${title}” will be terminated together with its tools. Unsaved work in it is lost.`,
            buttons: ['Stop', 'Cancel'],
          });
          await app.dialogs.answer('Cancel');
          await expect.poll(() => app.journal({ kind: 'dialog', action: 'answered' }).length).toBe(1);
          expect(processes.filter(isAlive)).toEqual(processes);
          expect((await row.query())?.visible).toBe(true);
        });

        await test.step('Step 2: Stop ends the agent, the shell and the program; the row leaves', async () => {
          await row.hover();
          await row.byId('stop').click();
          await app.dialogs.waitFor();
          await app.dialogs.answer('Stop');
          await expect.poll(() => processes.filter(isAlive), { timeout: 15_000 }).toEqual([]);
          await row.waitFor({ state: 'detached', timeoutMs: 15_000 });
          const line = await waitForLog(sandbox, 'backend', `stop: terminated pid ${claude.info.pid} `);
          const counts = new RegExp(`\\(${claude.info.sessionId}\\) and (\\d+) of (\\d+) processes it started`).exec(line);
          expect(counts, line).not.toBeNull();
          // At least the shell and its program (Windows adds the console host of the program).
          expect(Number(counts![2])).toBeGreaterThanOrEqual(2);
          // The CLI that runs the session (its runner) ended them: a job object on Windows, its process group elsewhere.
          expect(line).toContain('through its runner');
        });

        await test.step('Step 3: the runner tells the backend that the run ended as a success', async () => {
          await waitForLog(sandbox, 'backend', `ended with 0 (stopped)`);
        });
      } finally {
        killQuietly(processes);
      }
    });

  test('SES-23 · Resume runs claude --resume in the session\'s own folder, on the default subscription; the last folder stays',
    cases('SES-23'), async ({ card, hub, sandbox }) => {
      const siteB = workFolder(sandbox, 'site-b');
      const sessionId = await finishedClaudeSession(sandbox, hub, siteB, 'Site B checkout');
      const before = lastFolder(sandbox);

      await card.open();
      const recent = card.recent(sessionId);
      await recent.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
      await recent.byId('resume').click();

      await test.step('a terminal in site-b runs the CLI, which resumes the session on the main subscription', async () => {
        const resumed = await hub.nthAgent('claude', 1);
        expect(resumed.info.sessionId).toBe(sessionId);
        expect(resumed.info.args).toEqual(['--resume', sessionId]);
        expect(path.resolve(resumed.info.cwd ?? '')).toBe(path.resolve(siteB));
        expect(resumed.info.account).toBe('main');
        expect(path.resolve(hub.terminalRequests().at(-1)!.folder)).toBe(path.resolve(siteB));
      });

      await test.step('it moves from Recent to the running sessions; the last folder is not changed', async () => {
        await card.session(sessionId).waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
        await recent.waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
        expect(lastFolder(sandbox)).toBe(before);
      });
    });
});
