import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import type { McpPage, TokenForm } from '../../pages/settings/mcp-page';
import { TrayTools, type ToolsEntry } from '../../services/agents/tray-tools';
import type { Hub } from '../../services/hub/hub';
import type { TypedInput } from '../../services/hub/types';
import type { Sandbox } from '../../services/sandbox/sandbox';

const PROMPT = 'Fix the login page:\n"тест" and `quotes`';
const ROW_TIMEOUT_MS = 20_000;
const TOKEN = 'AGENTS_TOOLKIT_TOKEN';
/** What a token's text looks like: 256 random bits after the prefix. */
const TOKEN_TEXT = /^atk_[\w-]{43}$/;

/** The tray's MCP server in Claude's settings, as an agent starts it; null without the entry. */
function claudeEntry(sandbox: Sandbox): ToolsEntry | null {
  const files = [path.join(sandbox.home, '.claude.json'), path.join(sandbox.home, '.claude', '.claude.json')];
  for (const file of files.filter((candidate) => fs.existsSync(candidate))) {
    const settings = JSON.parse(fs.readFileSync(file, 'utf8')) as { mcpServers?: Record<string, ToolsEntry> };
    const entry = settings.mcpServers?.['agents-toolkit'];
    if (entry) return { args: entry.args, env: entry.env };
  }
  return null;
}

/** The same table in Codex's settings; empty without it. */
function codexTable(sandbox: Sandbox): string {
  const file = path.join(sandbox.home, '.codex', 'config.toml');
  const text = fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '';
  return text.split('\n[').find((table) => table.replace('[', '').startsWith('mcp_servers.agents-toolkit]')) ?? '';
}

/** The skill about the server among an agent's skills; null without it. */
function skillOf(sandbox: Sandbox, agent: '.claude' | '.codex'): string | null {
  const file = path.join(sandbox.home, agent, 'skills', 'agents-toolkit', 'SKILL.md');
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : null;
}

/** A token made on the page as a person does and saved; the entry the tray then wrote for Claude. */
async function give(mcp: McpPage, sandbox: Sandbox, form: TokenForm): Promise<ToolsEntry> {
  await mcp.open();
  await mcp.addToken({ subscriptions: ['main'], ...form });
  await mcp.ok.click();
  await expect.poll(() => claudeEntry(sandbox)?.env?.[TOKEN]).toMatch(TOKEN_TEXT);
  return claudeEntry(sandbox)!;
}

function typed(hub: Hub): TypedInput[] {
  return hub.sink('input').map((record) => record.body as TypedInput);
}

test.describe('Launch methods: sessions agents open', () => {
  test.use({ agents: ['claude', 'codex'] });

  let folder: string;
  let tools: TrayTools | null;

  test.beforeEach(({ sandbox }) => {
    folder = path.join(sandbox.home, 'site');
    fs.mkdirSync(folder, { recursive: true });
    tools = null;
  });

  test.afterEach(() => tools?.stop());

  test('LCH-17 · an agent opens a session: the prompt stands in its input and is not sent', cases('LCH-17'), async ({
    mcp, sandbox, hub,
  }) => {
    expect(claudeEntry(sandbox)).toBeNull();
    const entry = await give(mcp, sandbox, { name: 'Work', headless: true });
    expect(entry.args).toEqual(['mcp', '--open-session', '--headless']);
    tools = TrayTools.start(sandbox, entry);
    const names = await tools.names();
    expect(names).toEqual(['open_session', 'run_headless', 'headless_result', 'stop_headless', 'list_targets']);
    for (const name of names) expect(skillOf(sandbox, '.claude')).toContain(name);

    const answer = await tools.call('open_session', { agent: 'claude', folder, prompt: PROMPT });

    expect(answer).toMatchObject({ isError: false });
    expect(answer.text).toContain('waits for the user to send it');
    const claude = await hub.waitForAgent('claude');
    expect(claude.info.cwd).toBe(fs.realpathSync.native(folder));
    expect(typed(hub)).toEqual([{ pid: claude.info.pid, text: PROMPT }]);
    await claude.send({ type: 'exit' });

    await test.step('without the right to send it, a call that asks for it opens nothing', async () => {
      const refused = await tools!.call('open_session', { agent: 'claude', folder, prompt: PROMPT, send: true });
      expect(refused).toMatchObject({ isError: true });
      expect(refused.text).toContain('has not allowed this agent to send');
      expect(typed(hub)).toHaveLength(1);
    });

    await test.step('deleted: the entry goes, and a tool still open is refused', async () => {
      await mcp.open();
      await mcp.select('Work');
      await mcp.remove.click();
      await mcp.empty.waitFor({ state: 'visible' });
      await mcp.ok.click();
      await expect.poll(() => claudeEntry(sandbox)).toBeNull();
      await expect.poll(() => skillOf(sandbox, '.claude')).toBeNull();
      const refused = await tools!.call('open_session', { agent: 'claude', folder, prompt: PROMPT });
      expect(refused).toMatchObject({ isError: true });
      expect(refused.text).toContain("deleted this agent's token");
    });
  });

  test('LCH-18 · a run without a terminal is on the card, can be stopped, and answers its caller', cases('LCH-18'),
    async ({ mcp, sandbox, hub, app, card }) => {
      tools = TrayTools.start(sandbox, await give(mcp, sandbox, { name: 'Work', headless: true }));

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
    mcp, sandbox, hub, app,
  }) => {
    tools = TrayTools.start(sandbox, await give(mcp, sandbox, { name: 'Work', send: true }));
    // The agent asks something before its input, and the user ends it there.
    fs.writeFileSync(path.join(folder, '.sandbox-question'), '');

    const asked = tools.call('open_session', { agent: 'claude', folder, prompt: PROMPT, send: true });
    const claude = await hub.waitForAgent('claude');
    await claude.send({ type: 'exit' });

    const answer = await asked;
    expect(answer.text).toContain('Give the user the prompt');
    // No Enter either: on a question it would be an answer.
    expect(typed(hub)).toEqual([]);
    expect(await app.dialogs.waitFor()).toEqual({
      dialog: 'confirm',
      title: 'The prompt is not in the session',
      message: `An agent opened Claude in ${folder}, but its prompt did not get into the input. Copy it and paste it yourself.`,
      buttons: ['Copy prompt', 'Cancel'],
    });
    await app.dialogs.answer('Cancel');
  });

  test('LCH-20 · an agent that may send starts the work in an open terminal', cases('LCH-20'), async ({
    mcp, sandbox, hub,
  }) => {
    const entry = await give(mcp, sandbox, { name: 'Lead', send: true });
    expect(entry.args).toEqual(['mcp', '--open-session', '--send']);
    tools = TrayTools.start(sandbox, entry);
    expect(await tools.names()).toEqual(['open_session', 'list_targets']);

    const answer = await tools.call('open_session', { agent: 'claude', folder, prompt: PROMPT, send: true });

    expect(answer).toMatchObject({ isError: false });
    expect(answer.text).toContain('The prompt was sent');
    const claude = await hub.waitForAgent('claude');
    await expect.poll(() => typed(hub)).toEqual([
      { pid: claude.info.pid, text: PROMPT }, { pid: claude.info.pid, enter: true },
    ]);
    expect(hub.terminalRequests()).toHaveLength(1);
    await claude.send({ type: 'exit' });
  });

  test('LCH-21 · each subscription has the rights of its own token', cases('LCH-21'), async ({ mcp, sandbox }) => {
    await give(mcp, sandbox, { name: 'Work', send: true });
    expect(codexTable(sandbox)).toBe('');

    await test.step('a second token for Codex; a new one cannot be copied before it is saved', async () => {
      await mcp.open();
      await mcp.addToken({ name: 'Review', open: false, headless: true, skill: false, subscriptions: ['codex'] });
      await mcp.copy.waitFor({ state: 'disabled' });
      await mcp.settings.apply.click();
      await mcp.copy.waitFor({ state: 'enabled' });
      await expect.poll(() => codexTable(sandbox)).toContain("args = ['mcp', '--headless']");
      expect(codexTable(sandbox)).toContain(TOKEN);
      expect(codexTable(sandbox)).not.toContain(claudeEntry(sandbox)!.env![TOKEN]);
      expect(skillOf(sandbox, '.claude')).not.toBeNull();
      expect(skillOf(sandbox, '.codex')).toBeNull();
    });

    await test.step('Claude moved to the second token: its entry follows, and its first token is on nobody', async () => {
      await mcp.edit.click();
      await mcp.sheet.subscription('main').waitFor({ state: 'visible' });
      await mcp.sheet.fill({ name: 'Review', open: false, headless: true, subscriptions: ['main'] });
      expect((await mcp.row('Work').query())?.model?.Subscriptions).toBe('none');
      await mcp.ok.click();
      await expect.poll(() => claudeEntry(sandbox)?.args).toEqual(['mcp', '--headless']);
      await expect.poll(() => skillOf(sandbox, '.claude')).toBeNull();
      tools = TrayTools.start(sandbox, claudeEntry(sandbox)!);
      expect(await tools.names()).toEqual(['run_headless', 'headless_result', 'stop_headless', 'list_targets']);
    });
  });
});
