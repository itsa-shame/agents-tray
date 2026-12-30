import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import type { MethodPage } from '../../pages/settings/method-page';
import { TrayTools } from '../../services/agents/tray-tools';
import type { Hub } from '../../services/hub/hub';
import type { TypedInput } from '../../services/hub/types';
import type { Sandbox } from '../../services/sandbox/sandbox';

const PROMPT = 'Fix the login page:\n"тест" and `quotes`';
const ROW_TIMEOUT_MS = 20_000;

/** The tray's MCP server in Claude's settings: the arguments an agent starts it with; null without the entry. */
function entry(sandbox: Sandbox): string[] | null {
  const files = [path.join(sandbox.home, '.claude.json'), path.join(sandbox.home, '.claude', '.claude.json')];
  for (const file of files.filter((candidate) => fs.existsSync(candidate))) {
    const settings = JSON.parse(fs.readFileSync(file, 'utf8')) as
      { mcpServers?: Record<string, { args: string[] }> };
    const args = settings.mcpServers?.['agents-toolkit']?.args;
    if (args) return args;
  }
  return null;
}

/** Allows agents both, on the page as a person does; the arguments of the entry the tray then wrote. */
async function allowBoth(method: MethodPage, sandbox: Sandbox): Promise<string[]> {
  await method.open();
  await method.settings.byId('agents-open-sessions').click();
  await method.settings.byId('agents-run-headless').click();
  await method.ok.click();
  await expect.poll(() => entry(sandbox)).toEqual(['mcp', '--open-session', '--headless']);
  return entry(sandbox)!;
}

function typed(hub: Hub): TypedInput[] {
  return hub.sink('input').map((record) => record.body as TypedInput);
}

test.describe('Launch methods: sessions agents open', () => {
  test.use({ agents: ['claude'] });

  let folder: string;
  let tools: TrayTools | null;

  test.beforeEach(({ sandbox }) => {
    folder = path.join(sandbox.home, 'site');
    fs.mkdirSync(folder, { recursive: true });
    tools = null;
  });

  test.afterEach(() => tools?.stop());

  test('LCH-17 · an agent opens a session: the prompt stands in its input and is not sent', cases('LCH-17'), async ({
    method, sandbox, hub,
  }) => {
    expect(entry(sandbox)).toBeNull();
    tools = TrayTools.start(sandbox, await allowBoth(method, sandbox));
    expect(await tools.names()).toEqual(['open_session', 'run_headless', 'headless_result', 'stop_headless', 'list_targets']);

    const answer = await tools.call('open_session', { agent: 'claude', folder, prompt: PROMPT });

    expect(answer).toMatchObject({ isError: false });
    expect(answer.text).toContain('waits for the user to send it');
    const claude = await hub.waitForAgent('claude');
    expect(claude.info.cwd).toBe(fs.realpathSync.native(folder));
    expect(typed(hub)).toEqual([{ pid: claude.info.pid, text: PROMPT }]);
    await claude.send({ type: 'exit' });

    await test.step('unticked: the entry goes, and a tool still open is refused', async () => {
      await method.open();
      await method.settings.byId('agents-open-sessions').click();
      await method.settings.byId('agents-run-headless').click();
      await method.ok.click();
      await expect.poll(() => entry(sandbox)).toBeNull();
      const refused = await tools!.call('open_session', { agent: 'claude', folder, prompt: PROMPT });
      expect(refused).toMatchObject({ isError: true });
      expect(refused.text).toContain('has not allowed');
    });
  });

  test('LCH-18 · a run without a terminal is on the card, can be stopped, and answers its caller', cases('LCH-18'),
    async ({ method, sandbox, hub, app, card }) => {
      tools = TrayTools.start(sandbox, await allowBoth(method, sandbox));

      await test.step('the answer comes back to the agent that asked', async () => {
        const asked = tools!.call('run_headless', { agent: 'claude', folder, prompt: 'What is wrong here?' });
        const run = await hub.nthAgent('claude', 0);
        expect(run.info.headless).toBe('What is wrong here?');
        await run.send({ type: 'answer', text: 'The cache.' });
        await run.send({ type: 'exit' });
        expect((await asked).text).toContain('The cache.');
        expect(hub.terminalRequests()).toHaveLength(0);
      });

      await test.step('a run on the card says it has no terminal; Stop ends it and tells the caller', async () => {
        const asked = tools!.call('run_headless', { agent: 'claude', folder, prompt: 'Review the cache\nand more' });
        await hub.nthAgent('claude', 1);
        await card.open();
        const row = card.window.byId('session:*');
        const shown = await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
        expect(shown?.model?.['Row.Title']).toBe('Review the cache');
        expect(shown?.model?.['Row.Details']).toMatch(/no terminal$/);
        await row.hover();
        await row.byId('stop').click();
        await app.dialogs.waitFor();
        await app.dialogs.answer('Stop');
        const answer = await asked;
        expect(answer.isError).toBe(true);
        expect(answer.text).toContain('The run was stopped.');
      });
    });

  test('LCH-19 · a prompt that did not get into the input is offered to copy', cases('LCH-19'), async ({
    method, sandbox, hub, app,
  }) => {
    tools = TrayTools.start(sandbox, await allowBoth(method, sandbox));
    // The agent asks something before its input, and the user ends it there.
    fs.writeFileSync(path.join(folder, '.sandbox-question'), '');

    const asked = tools.call('open_session', { agent: 'claude', folder, prompt: PROMPT });
    const claude = await hub.waitForAgent('claude');
    await claude.send({ type: 'exit' });

    const answer = await asked;
    expect(answer.text).toContain('Give the user the prompt');
    expect(typed(hub)).toEqual([]);
    expect(await app.dialogs.waitFor()).toEqual({
      dialog: 'confirm',
      title: 'The prompt is not in the session',
      message: `An agent opened Claude in ${folder}, but its prompt did not get into the input. Copy it and paste it yourself.`,
      buttons: ['Copy prompt', 'Cancel'],
    });
    await app.dialogs.answer('Cancel');
  });
});
