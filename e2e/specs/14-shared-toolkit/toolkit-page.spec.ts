import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { querySettings } from '../../helpers/db';
import { CLIENT } from '../../services/clients';
import type { Sandbox } from '../../services/sandbox/sandbox';
import {
  addClaudeServer, backupFolders, codexConfig, mainFolders, readSkill, skillNames, writeSkill,
} from '../../services/toolkit/toolkit-files';

const SLOW = { timeoutMs: 30_000 } as const;

/** general_settings.shared_toolkit: 1 while the toolkit is on. */
function savedToolkit(sandbox: Sandbox): number | null {
  return querySettings<{ shared_toolkit: number }>(sandbox, 'select gs.shared_toolkit from general_settings gs')[0]
    ?.shared_toolkit ?? null;
}

test.describe('Shared toolkit: the Toolkit page and the first merge', () => {
  test.skip(!CLIENT.settingsPages.includes('Toolkit'), 'this client has no Toolkit page yet');
  test.use({ agents: ['claude', 'codex'] });

  test('KIT-01 · off at first: the switch unticked, every subscription ticked, nothing written', cases('KIT-01'),
    async ({ sandbox, settings }) => {
      await settings.open('Toolkit');
      const page = settings.toolkit;

      await page.subscription('main').waitFor({ state: 'visible' });
      expect((await page.enable.query())?.isChecked).toBe(false);
      expect((await page.counts.query())?.visible ?? false).toBe(false);
      for (const id of ['main', 'codex']) expect((await page.subscription(id).query())?.isChecked).toBe(true);
      expect((await page.subscription('main').query())?.text).toBe('Main (Claude)');
      expect((await page.subscription('codex').query())?.text).toBe('Main (Codex)');
      expect(fs.existsSync(path.join(sandbox.dataDir, 'toolkit'))).toBe(false);
    });

  test('KIT-02 · turning it on merges the folders after a choice for each difference', cases('KIT-02', 'KIT-06'),
    async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'review', 'Review the diff.');
      writeSkill(folders.codex, 'review', 'Review every file.');
      writeSkill(folders.claude, 'notes', 'Keep notes.');
      addClaudeServer(sandbox, 'files', 'npx', ['-y', 'server-files']);

      await settings.open('Toolkit');
      const page = settings.toolkit;
      await page.subscription('main').waitFor({ state: 'visible' });

      await test.step('ticked: the sheet lists the conflict with a variant per folder, Next waits for a choice', async () => {
        await page.enable.click();
        await page.sheet.waitOpen('toolkit-merge');
        expect((await page.sheet.title.query())?.text).toBe('Turn on the shared toolkit');
        await page.conflict('skills/review').waitFor({ state: 'visible', ...SLOW });
        expect((await page.variants('skills/review')).map((variant) => variant.label))
          .toEqual(['From Main (Claude)', 'From Main (Codex)']);
        expect((await page.sheet.next.query())?.enabled).toBe(false);
        // Nothing is written before the merge.
        expect(readSkill(folders.codex, 'review')).toContain('Review every file.');
        expect((await page.enable.query())?.isChecked).toBe(false);
      });

      await test.step('Claude\'s chosen: Changes names what Codex gets', async () => {
        await page.choose('skills/review', 'Main (Claude)');
        await page.next();
        await page.sheet.step('Changes').waitFor({ match: { 'model.IsCurrent': true }, ...SLOW });
        const changes = (await page.changes.query())?.text ?? '';
        expect(changes.split(/\r?\n/)).toEqual([
          'Main (Codex)',
          '    added · skill notes',
          '    replaced · skill review',
          '    added · MCP server files',
        ]);
      });

      await test.step('Turn on: the switch is ticked, the counts show, Codex holds Claude\'s entries', async () => {
        await page.next();
        await page.sheet.waitClosed('toolkit-merge');
        await page.enable.waitFor({ match: { isChecked: true } });
        await page.counts.waitFor({ text: 'skills: 2 · rules: 0 · agents: 0 · MCP servers: 1', ...SLOW });
        expect(savedToolkit(sandbox)).toBe(1);
        expect(readSkill(folders.codex, 'review')).toContain('Review the diff.');
        expect(skillNames(folders.codex)).toEqual(['notes', 'review']);
        expect(codexConfig(sandbox)).toContain('[mcp_servers.files]');
        const backups = backupFolders(sandbox);
        expect(backups.map((folder) => path.basename(folder))).toContain('local-codex');
      });

      await test.step('unticked: off at once, every folder keeps what it holds and nothing more is carried', async () => {
        await page.enable.click();
        await page.enable.waitFor({ match: { isChecked: false } });
        await page.counts.waitFor({ state: 'hidden' });
        expect(savedToolkit(sandbox)).toBe(0);
        writeSkill(folders.claude, 'after', 'Too late.');
        await new Promise((resolve) => setTimeout(resolve, 5_000));
        expect(skillNames(folders.codex)).toEqual(['notes', 'review']);
        expect(skillNames(folders.claude)).toEqual(['after', 'notes', 'review']);
      });
    });

  test('KIT-02 · Cancel leaves the switch off and the folders as they were', cases('KIT-02'),
    async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'notes', 'Keep notes.');

      await settings.open('Toolkit');
      const page = settings.toolkit;
      await page.enable.click();
      await page.sheet.waitOpen('toolkit-merge');
      await page.noConflicts.waitFor({ state: 'visible', ...SLOW });
      await page.next();
      await page.sheet.step('Changes').waitFor({ match: { 'model.IsCurrent': true }, ...SLOW });
      await page.sheet.dismiss('toolkit-merge');

      expect((await page.enable.query())?.isChecked).toBe(false);
      // Nothing was saved: no settings row yet, or the setting off.
      expect(savedToolkit(sandbox) ?? 0).toBe(0);
      expect(skillNames(folders.codex)).toEqual([]);
    });
});
