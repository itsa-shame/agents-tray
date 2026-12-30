import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { CLIENT } from '../../services/clients';
import { memoryFolder } from '../../services/memory/memory-tools';
import type { Sandbox } from '../../services/sandbox/sandbox';

const SLOW = { timeoutMs: 30_000 } as const;

/** The agents' own files the store's entries go into, by a short name. */
function agentFiles(sandbox: Sandbox): Record<string, string> {
  return {
    claudeJson: path.join(sandbox.home, '.claude.json'),
    claudeSettings: path.join(sandbox.home, '.claude', 'settings.json'),
    codexConfig: path.join(sandbox.home, '.codex', 'config.toml'),
    codexHooks: path.join(sandbox.home, '.codex', 'hooks.json'),
  };
}

/** The files that name the store now. */
function connected(sandbox: Sandbox): string[] {
  return Object.entries(agentFiles(sandbox))
    .filter(([, file]) => fs.existsSync(file) && fs.readFileSync(file, 'utf8').includes('ai-memory'))
    .map(([name]) => name)
    .sort();
}

test.describe('Shared memory: a subscription\'s own switch', () => {
  test.skip(!CLIENT.settingsPages.includes('Memory'), 'this client has no Memory page yet');
  test.use({ memoryStore: true, agents: ['claude', 'codex'] });

  test('MEM-05 · a connected subscription gets the store\'s entries, an unticked one loses them', cases('MEM-05'),
    async ({ sandbox, settings, subscriptions }) => {
      const files = agentFiles(sandbox);

      await test.step('off on this computer: the switch is ticked, the line says nothing is written yet', async () => {
        await subscriptions.open();
        await subscriptions.chooseAgent('Codex');
        const sheet = await subscriptions.openSubscription('codex');
        await sheet.memoryConnect.waitFor({ state: 'visible' });
        expect((await sheet.memoryConnect.query())?.isChecked).toBe(true);
        await sheet.memoryHelp.waitFor({ contains: 'Shared memory is off on this computer' });
        expect(connected(sandbox)).toEqual([]);
        await subscriptions.sheet.dismiss('subscription');
      });

      await test.step('shared memory on: both agents\' folders name the store\'s program, without address or token', async () => {
        await settings.goTo('Memory');
        await settings.memory.enable.click();
        await settings.memory.state.waitFor({ text: 'running', ...SLOW });
        await expect.poll(() => connected(sandbox)).toEqual(['claudeJson', 'claudeSettings', 'codexConfig', 'codexHooks']);

        const server = JSON.parse(fs.readFileSync(files.claudeJson, 'utf8')).mcpServers['ai-memory'];
        expect(server.type).toBe('stdio');
        // Through the tray's CLI, which records who writes a page (docs/memory-browser/PLAN.md).
        expect(path.basename(server.command)).toMatch(/^agents-toolkit-cli(\.exe)?$/);
        expect(server.args.slice(0, 6)).toEqual(['memory-bridge', '--agent', 'claude', '--account', 'main', '--']);
        expect(server.args[6].startsWith(memoryFolder(sandbox.dataDir))).toBe(true);
        expect(server.args.slice(7)).toEqual(['mcp-bridge', '--data-dir', path.join(memoryFolder(sandbox.dataDir), 'data')]);
        expect(Object.keys(JSON.parse(fs.readFileSync(files.claudeSettings, 'utf8')).hooks)).toHaveLength(12);
        expect(Object.keys(JSON.parse(fs.readFileSync(files.codexHooks, 'utf8')).hooks)).toHaveLength(8);
        const config = fs.readFileSync(files.codexConfig, 'utf8');
        expect(config).toContain('[mcp_servers.ai-memory]');
        const entries = JSON.stringify(server) + config.slice(config.indexOf('[mcp_servers.ai-memory]')) +
          fs.readFileSync(files.codexHooks, 'utf8');
        expect(entries).not.toMatch(/127\.0\.0\.1|token|http/i);
      });

      await test.step('Codex unticked: its two files lose the entries, Claude keeps them', async () => {
        await settings.goTo('Subscriptions');
        const sheet = await subscriptions.openSubscription('codex');
        await sheet.memoryHelp.waitFor({ contains: '/hooks' });
        await sheet.memoryConnect.click();
        await sheet.memoryConnect.waitFor({ match: { isChecked: false } });
        expect((await sheet.memoryHelp.query())?.text).not.toContain('/hooks');
        await sheet.saveAndClose();
        await expect.poll(() => connected(sandbox)).toEqual(['claudeJson', 'claudeSettings']);
      });

      await test.step('shared memory off: nothing names the store any more', async () => {
        await settings.goTo('Memory');
        await settings.memory.enable.click();
        await settings.memory.state.waitFor({ text: 'off', ...SLOW });
        await expect.poll(() => connected(sandbox)).toEqual([]);
      });
    });
});
