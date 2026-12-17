import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { account, sharedMemory } from '../../helpers/db';
import { CLIENT } from '../../services/clients';
import type { Sandbox } from '../../services/sandbox/sandbox';

const TRANSFER_TIMEOUT_MS = 15_000;

const CLAUDE_SKILL = [
  '---',
  'name: review',
  'description: Reviews a change',
  'allowed-tools: Read, Grep',
  '---',
  '',
  'Read the diff.',
  '',
].join('\n');

const CLAUDE_RULE = ['---', 'paths:', '  - "src/api/**"', '---', '', 'Validate input.', ''].join('\n');

function write(file: string, text: string): void {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, text);
}

/** Adds an MCP server to Claude Code's .claude.json, whatever else the file holds. */
function addClaudeServer(sandbox: Sandbox, name: string, entry: object): void {
  const file = path.join(sandbox.home, '.claude.json');
  const root = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : {};
  root.mcpServers = { ...(root.mcpServers ?? {}), [name]: entry };
  fs.writeFileSync(file, JSON.stringify(root, null, 2));
}

test.describe('Subscriptions: skills, rules and MCP servers between agents', () => {
  test.skip(!CLIENT.settingsPages.includes('Memory'), 'this client has no copy between agents yet');
  test.use({ agents: ['claude', 'codex'] });

  test('SUB-47 · Copy to another agent lists what changes there with what its agent will not honour, then copies with a backup',
    cases('SUB-47'), async ({ sandbox, subscriptions }) => {
      const claude = path.join(sandbox.home, '.claude');
      const codex = path.join(sandbox.home, '.codex');
      write(path.join(claude, 'skills', 'review', 'SKILL.md'), CLAUDE_SKILL);
      write(path.join(claude, 'rules', 'api.md'), CLAUDE_RULE);
      write(path.join(claude, 'CLAUDE.md'), 'Claude\'s instructions.\n');
      addClaudeServer(sandbox, 'docs', { type: 'http', url: 'https://mcp.example.com/mcp' });
      write(path.join(codex, 'skills', 'review', 'SKILL.md'), 'Codex\'s own review\n');
      write(path.join(codex, 'skills', 'own', 'SKILL.md'), 'Codex\'s own skill\n');
      write(path.join(codex, 'AGENTS.md'), 'Answer briefly.\n');
      await subscriptions.open();
      await subscriptions.chooseAgent('Claude');
      const form = subscriptions.transferForm;

      await test.step('the sheet opens for the selected subscription; its only target is chosen at once', async () => {
        await subscriptions.transfer.waitFor({ state: 'disabled' });
        await subscriptions.selectRow('main');
        await subscriptions.transfer.waitFor({ state: 'enabled' });
        await subscriptions.transfer.click();
        await subscriptions.sheet.waitOpen('transfer');
        await form.title.waitFor({ contains: 'Main' });
        await form.target.waitFor({ match: { selectedValue: 'codex' } });
        await form.toKinds();
        expect((await form.kind('skills').query())?.isChecked).toBe(true);
        expect((await form.kind('instructions').query())?.isChecked).toBe(false);
      });

      await test.step('the preview names each change and what Codex will not honour of it; a tick filters it', async () => {
        await form.review(TRANSFER_TIMEOUT_MS);
        await expect.poll(() => form.lines(), { timeout: TRANSFER_TIMEOUT_MS }).toEqual([
          'replaced · skill review',
          '    Codex does not read: allowed-tools',
          'added · rule api',
          '    Codex will read it in every session: there it cannot be tied to some files or loaded on demand',
          'added · MCP server docs',
        ]);
        await form.backToKinds();
        await form.kind('skills').click();
        await form.review();
        await expect.poll(() => form.changeLines()).toEqual(['added · rule api', 'added · MCP server docs']);
        await form.backToKinds();
        await form.kind('skills').click();
        await form.kind('instructions').click();
        await form.review();
        await expect.poll(() => form.changeLines())
          .toEqual(['replaced · skill review', 'added · rule api', 'added · MCP server docs', 'replaced · instructions']);
        await form.backToKinds();
        await form.kind('instructions').click();
        await form.review();
        await form.apply.waitFor({ state: 'enabled' });
      });

      await test.step('Copy writes the three entries Codex\'s way, keeps what is Codex\'s own and backs up what it replaced', async () => {
        await form.apply.click();
        await form.done.waitFor({ contains: 'Done: 3 copied', timeoutMs: TRANSFER_TIMEOUT_MS });
        expect(fs.readFileSync(path.join(codex, 'skills', 'review', 'SKILL.md'), 'utf8')).toBe(CLAUDE_SKILL);
        expect(fs.readFileSync(path.join(codex, 'skills', 'own', 'SKILL.md'), 'utf8')).toBe('Codex\'s own skill\n');
        const instructions = fs.readFileSync(path.join(codex, 'AGENTS.md'), 'utf8');
        expect(instructions.startsWith('Answer briefly.\n')).toBe(true);
        expect(instructions).toContain('<!-- rule: api -->');
        expect(instructions).toContain('Applies to files matching: `src/api/**`');
        expect(instructions).toContain('Validate input.');
        const config = fs.readFileSync(path.join(codex, 'config.toml'), 'utf8');
        expect(config).toContain('[mcp_servers.docs]');
        expect(config).toContain('url = \'https://mcp.example.com/mcp\'');
        const backups = fs.readdirSync(path.join(sandbox.dataDir, 'sync-backups'));
        expect(backups).toHaveLength(1);
        expect(backups[0]).toMatch(/-codex-codex$/);
        expect(fs.readFileSync(
          path.join(sandbox.dataDir, 'sync-backups', backups[0], 'skills', 'review', 'SKILL.md'), 'utf8'))
          .toBe('Codex\'s own review\n');
        // Nothing of the source changed.
        expect(fs.readFileSync(path.join(claude, 'rules', 'api.md'), 'utf8')).toBe(CLAUDE_RULE);
        await form.cancel.click();
        await subscriptions.sheet.waitClosed('transfer');
      });

      await test.step('a second copy has nothing to change', async () => {
        await subscriptions.selectRow('main');
        await subscriptions.transfer.click();
        await form.toKinds();
        await form.review(TRANSFER_TIMEOUT_MS);
        await form.nothing.waitFor({ state: 'visible', timeoutMs: TRANSFER_TIMEOUT_MS });
        await form.apply.waitFor({ state: 'disabled' });
        await form.cancel.click();
      });
    });

  test('SUB-48 · a new subscription takes skills, rules and MCP servers from the subscriptions ticked, of any agent',
    cases('SUB-48'), async ({ sandbox, subscriptions }) => {
      const claude = path.join(sandbox.home, '.claude');
      const codex = path.join(sandbox.home, '.codex');
      write(path.join(claude, 'skills', 'review', 'SKILL.md'), 'Claude\'s review\n');
      write(path.join(claude, 'skills', 'plan', 'SKILL.md'), 'Claude\'s plan\n');
      write(path.join(claude, 'rules', 'style.md'), 'Use tabs.\n');
      addClaudeServer(sandbox, 'docs', { type: 'http', url: 'https://mcp.example.com/mcp' });
      write(path.join(codex, 'skills', 'review', 'SKILL.md'), 'The master\'s review\n');
      const folder = path.join(sandbox.dataDir, 'codex', 'work');
      await subscriptions.open();
      await subscriptions.chooseAgent('Codex');
      const form = subscriptions.folderForm;

      await test.step('the form lists the machine\'s subscriptions, none ticked, and the common memory\'s switch ticked', async () => {
        await subscriptions.add.click();
        await form.open();
        // The sources come once the window has read the machine's subscriptions.
        await form.source('main').waitFor({ match: { isChecked: false } });
        expect((await form.source('codex').query())?.isChecked).toBe(false);
        expect((await form.memory.query())?.isChecked).toBe(true);
        expect((await form.sourcesPreview.query())?.visible ?? false).toBe(false);
      });

      await test.step('ticking Claude\'s subscription shows what a new Codex folder would take from it', async () => {
        await form.source('main').click();
        await expect.poll(() => form.sourceLines(), { timeout: TRANSFER_TIMEOUT_MS }).toEqual([
          'added · skill plan',
          'added · skill review',
          'added · rule style',
          'added · MCP server docs',
        ]);
      });

      await test.step('the new folder keeps the master\'s skill of the same name and takes the rest; the switch is saved', async () => {
        await form.memory.click();
        await form.memory.waitFor({ match: { isChecked: false } });
        await form.add('Work');
        await expect.poll(() => account(sandbox, 'work')?.agent, { timeout: TRANSFER_TIMEOUT_MS }).toBe('codex');
        expect(sharedMemory(sandbox, 'work')).toBe(false);
        expect(fs.readFileSync(path.join(folder, 'skills', 'review', 'SKILL.md'), 'utf8')).toBe('The master\'s review\n');
        expect(fs.readFileSync(path.join(folder, 'skills', 'plan', 'SKILL.md'), 'utf8')).toBe('Claude\'s plan\n');
        const instructions = fs.readFileSync(path.join(folder, 'AGENTS.md'), 'utf8');
        expect(instructions).toContain('<!-- rule: style -->');
        expect(instructions).toContain('Use tabs.');
        expect(fs.readFileSync(path.join(folder, 'config.toml'), 'utf8')).toContain('[mcp_servers.docs]');
        expect(fs.existsSync(path.join(sandbox.dataDir, 'sync-backups'))).toBe(false);
      });
    });
});
