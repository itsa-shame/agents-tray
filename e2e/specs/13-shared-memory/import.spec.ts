import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { CLIENT } from '../../services/clients';
import { memoryFolder, memoryPageFile, writeClaudeNotes } from '../../services/memory/memory-tools';

const SLOW = { timeoutMs: 30_000 } as const;

test.describe('Shared memory: Claude Code\'s own notes', () => {
  test.skip(!CLIENT.settingsPages.includes('Memory'), 'this client has no Memory page yet');
  test.use({ memoryStore: true, agents: ['claude'] });

  test('MEM-07 · Claude Code\'s notes are imported by project and type, once', cases('MEM-07'),
    async ({ sandbox, settings }) => {
      const site = path.join(sandbox.home, 'Projects', 'site');
      const notes = writeClaudeNotes(path.join(sandbox.home, '.claude'), site, [
        { file: 'sql-style', type: 'feedback', description: 'Write SQL in lowercase', body: 'Use acronyms as aliases.' },
        { file: 'release-plan', type: 'project', description: 'What ships next', body: 'The API first.' },
      ]);
      const noteText = fs.readFileSync(path.join(notes, 'sql-style.md'), 'utf8');
      const imported = memoryPageFile(sandbox.dataDir, 'site', 'imported/claude/sql-style.md');
      await settings.open('Memory');
      const page = settings.memory;
      const feedback = page.importRow('site', 'feedback');

      await test.step('off: the import is not offered', async () => {
        await page.state.waitFor({ text: 'off' });
        expect((await page.importFind.query())?.visible ?? false).toBe(false);
      });

      await test.step('looked for: a check box per project and type, none ticked, Import greyed out', async () => {
        await page.enable.click();
        await page.state.waitFor({ text: 'running', ...SLOW });
        await page.importFind.click();

        await feedback.waitFor({ text: 'site · feedback · notes: 1, new: 1', ...SLOW });
        expect((await page.importRow('site', 'project').query())?.text).toBe('site · project · notes: 1, new: 1');
        expect((await feedback.query())?.isChecked).toBe(false);
        expect((await page.importRun.query())?.enabled).toBe(false);
        expect(fs.existsSync(imported)).toBe(false);
      });

      await test.step('the ticked group is written as pages of its project; the notes stay as they were', async () => {
        await feedback.click();
        await page.importRun.click();

        await page.importDone.waitFor({ text: 'Imported: written 1, unchanged 0.', ...SLOW });
        await feedback.waitFor({ text: 'site · feedback · notes: 1, new: 0' });
        expect((await feedback.query())?.isChecked).toBe(false);
        const text = fs.readFileSync(imported, 'utf8');
        expect(text).toContain('title: sql-style');
        expect(text).toContain('kind: rule');
        expect(text).toContain('tags: [claude-memory, feedback]');
        expect(text).toContain('Write SQL in lowercase\n\nUse acronyms as aliases.');
        expect(text).toMatch(/_Imported from Claude Code's memory \(feedback\), written \d{4}-\d{2}-\d{2}\._/);
        expect(fs.existsSync(memoryPageFile(sandbox.dataDir, 'site', 'imported/claude/release-plan.md'))).toBe(false);
        expect(fs.readFileSync(path.join(notes, 'sql-style.md'), 'utf8')).toBe(noteText);
        expect(Object.keys(JSON.parse(fs.readFileSync(path.join(memoryFolder(sandbox.dataDir), 'imports.json'), 'utf8'))))
          .toEqual([path.join(notes, 'sql-style.md')]);
      });

      await test.step('a second import of the same group writes nothing', async () => {
        await feedback.click();
        await page.importRun.click();

        await page.importDone.waitFor({ text: 'Imported: written 0, unchanged 1.', ...SLOW });
      });

      await test.step('the store off: the import goes away', async () => {
        await page.enable.click();
        await page.state.waitFor({ text: 'off', ...SLOW });
        await page.importFind.waitFor({ state: 'hidden' });
      });
    });
});
