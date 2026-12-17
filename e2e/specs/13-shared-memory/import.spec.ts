import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { CLIENT } from '../../services/clients';
import {
  memoryFolder, memoryPageFile, writeAgyKnowledge, writeClaudeNotes, writeCodexMemories,
} from '../../services/memory/memory-tools';

const SLOW = { timeoutMs: 30_000 } as const;

test.describe('Shared memory: the agents\' own notes', () => {
  test.skip(!CLIENT.settingsPages.includes('Memory'), 'this client has no Memory page yet');
  test.use({ memoryStore: true, agents: ['claude'] });

  test('MEM-07 · Claude Code\'s notes are imported by project and type, once', cases('MEM-07'),
    async ({ sandbox, settings }) => {
      const site = path.join(sandbox.home, 'Projects', 'site');
      const notes = writeClaudeNotes(path.join(sandbox.home, '.claude'), site, [
        {
          file: 'sql-style', type: 'feedback', description: 'Write SQL in lowercase',
          // Outside ASCII: the text goes to the store's program as UTF-8, whatever the system's code page.
          body: 'Use acronyms as aliases. Пиши sql строчными — всегда.',
        },
        { file: 'release-plan', type: 'project', description: 'What ships next', body: 'The API first.' },
      ]);
      const noteText = fs.readFileSync(path.join(notes, 'sql-style.md'), 'utf8');
      const imported = memoryPageFile(sandbox.dataDir, 'site', 'imported/claude/sql-style.md');
      await settings.open('Memory');
      const page = settings.memory;
      const feedback = page.importRow('claude', 'site', 'feedback');

      await test.step('off: the import is not offered', async () => {
        await page.state.waitFor({ text: 'off' });
        expect((await page.importFind.query())?.visible ?? false).toBe(false);
      });

      await test.step('looked for: a check box per project and type, none ticked, Import greyed out', async () => {
        await page.enable.click();
        await page.state.waitFor({ text: 'running', ...SLOW });
        await page.importFind.click();

        await feedback.waitFor({ text: 'Claude · site · feedback · notes: 1, new: 1', ...SLOW });
        expect((await page.importRow('claude', 'site', 'project').query())?.text).toBe('Claude · site · project · notes: 1, new: 1');
        expect((await feedback.query())?.isChecked).toBe(false);
        expect((await page.importRun.query())?.enabled).toBe(false);
        expect(fs.existsSync(imported)).toBe(false);
      });

      await test.step('the ticked group is written as pages of its project; the notes stay as they were', async () => {
        await feedback.click();
        await page.importRun.click();

        await page.importDone.waitFor({ text: 'Imported: written 1, unchanged 0.', ...SLOW });
        await page.backToChoose();
        await feedback.waitFor({ text: 'Claude · site · feedback · notes: 1, new: 0' });
        expect((await feedback.query())?.isChecked).toBe(false);
        const text = fs.readFileSync(imported, 'utf8');
        expect(text).toContain('title: sql-style');
        expect(text).toContain('kind: rule');
        expect(text).toContain('tags: [claude-memory, feedback]');
        expect(text).toContain('Write SQL in lowercase\n\nUse acronyms as aliases. Пиши sql строчными — всегда.');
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
        await page.closeImport();
        await page.enable.click();
        await page.state.waitFor({ text: 'off', ...SLOW });
        await page.importFind.waitFor({ state: 'hidden' });
      });
    });

  test('MEM-09 · Clean all asks first, then empties the store and forgets what was imported', cases('MEM-09'),
    async ({ app, sandbox, settings }) => {
      const site = path.join(sandbox.home, 'Projects', 'site');
      writeClaudeNotes(path.join(sandbox.home, '.claude'), site, [
        { file: 'sql-style', type: 'feedback', description: 'Write SQL in lowercase', body: 'Use acronyms as aliases.' },
      ]);
      const imported = memoryPageFile(sandbox.dataDir, 'site', 'imported/claude/sql-style.md');
      const ledger = path.join(memoryFolder(sandbox.dataDir), 'imports.json');
      await settings.open('Memory');
      const page = settings.memory;
      const feedback = page.importRow('claude', 'site', 'feedback');
      await page.enable.click();
      await page.state.waitFor({ text: 'running', ...SLOW });
      await page.importFind.click();
      await feedback.waitFor({ ...SLOW });
      await feedback.click();
      await page.importRun.click();
      await page.importDone.waitFor({ text: 'Imported: written 1, unchanged 0.', ...SLOW });
      expect(fs.existsSync(imported)).toBe(true);
      await page.closeImport();

      await test.step('a no to the question leaves everything', async () => {
        await page.clean.click();
        const dialog = await app.dialogs.waitFor();
        expect(dialog.title).toBe('Clean the shared memory?');
        await app.dialogs.answer('Cancel');

        await expect.poll(async () => (await page.clean.query())?.enabled).toBe(true);
        expect(fs.existsSync(imported)).toBe(true);
        expect(fs.existsSync(ledger)).toBe(true);
        expect((await page.cleaned.query())?.visible ?? false).toBe(false);
      });

      await test.step('a yes removes the pages and the record of the import, and the store runs again', async () => {
        await page.clean.click();
        await app.dialogs.waitFor();
        await app.dialogs.answer('Clean all');

        await page.cleaned.waitFor({ text: 'The shared memory is empty.', ...SLOW });
        await page.state.waitFor({ text: 'running', ...SLOW });
        expect(fs.existsSync(imported)).toBe(false);
        expect(fs.existsSync(ledger)).toBe(false);
        expect((await feedback.query())?.visible ?? false).toBe(false);
      });

      await test.step('the notes can be imported again: they count as new', async () => {
        await page.importFind.click();
        await feedback.waitFor({ text: 'Claude · site · feedback · notes: 1, new: 1', ...SLOW });
      });
    });

  test('MEM-08 · Codex\'s memories and Antigravity\'s knowledge are imported, each to its project or to all',
    cases('MEM-08'), async ({ sandbox, settings }) => {
      const site = path.join(sandbox.home, 'Projects', 'site');
      const memories = writeCodexMemories(path.join(sandbox.home, '.codex'), site);
      const topic = writeAgyKnowledge(path.join(sandbox.home, '.gemini'));
      await settings.open('Memory');
      const page = settings.memory;
      const handbook = page.importRow('codex', '_global', 'handbook');
      const session = page.importRow('codex', 'site', 'session');
      const knowledge = page.importRow('antigravity', '_global', 'knowledge');

      await test.step('looked for: a row per agent, project and type; what is about no project reads as all', async () => {
        await page.enable.click();
        await page.state.waitFor({ text: 'running', ...SLOW });
        await page.importFind.click();

        await handbook.waitFor({ text: 'Codex · all projects · handbook · notes: 1, new: 1', ...SLOW });
        expect((await page.importRow('codex', '_global', 'summary').query())?.text)
          .toBe('Codex · all projects · summary · notes: 1, new: 1');
        expect((await session.query())?.text).toBe('Codex · site · session · notes: 1, new: 1');
        expect((await knowledge.query())?.text).toBe('Antigravity · all projects · knowledge · notes: 1, new: 1');
      });

      await test.step('the filter narrows the rows; Select all ticks the ones shown and keeps the hidden ticks', async () => {
        expect((await page.importTicked.query())?.text).toBe('Ticked: 0 of 4');
        await knowledge.click();
        await page.importFilter.fill('CODEX  all');

        await session.waitFor({ state: 'hidden' });
        await knowledge.waitFor({ state: 'hidden' });
        expect((await handbook.query())?.visible).toBe(true);
        expect((await page.importSelectAll.query())?.text).toBe('Select all');

        await page.importSelectAll.click();

        await page.importTicked.waitFor({ text: 'Ticked: 3 of 4' });
        expect((await page.importSelectAll.query())?.text).toBe('Clear selection');

        await page.importFilter.fill('');
        await session.waitFor({});
        // The summary was ticked with the handbook: unticked here, so the import leaves it out.
        await page.importRow('codex', '_global', 'summary').click();
        await session.click();
        await page.importTicked.waitFor({ text: 'Ticked: 3 of 4' });
      });

      await test.step('the ticked groups are written: the session to its project, the others for all projects', async () => {
        await page.importRun.click();

        await page.importDone.waitFor({ text: 'Imported: written 3, unchanged 0.', ...SLOW });
        const book = fs.readFileSync(memoryPageFile(sandbox.dataDir, '_global', 'imported/codex/memory.md'), 'utf8');
        expect(book).toContain('tags: [codex-memory, handbook]');
        expect(book).toContain('Use the staging database.');
        expect(book).toMatch(/_Imported from Codex's memory \(handbook\), written \d{4}-\d{2}-\d{2}\._/);
        const told = fs.readFileSync(
          memoryPageFile(sandbox.dataDir, 'site', 'imported/codex/2026-03-04t05-06-07-ab12-deploy.md'), 'utf8');
        expect(told).toContain('The deploy runs from the release branch.');
        expect(told).toContain('_Imported from Codex\'s memory (session), written 2026-03-04._');
        expect(told).not.toContain('thread_id');
        const item = fs.readFileSync(
          memoryPageFile(sandbox.dataDir, '_global', 'imported/antigravity/site-deploy.md'), 'utf8');
        expect(item).toContain('title: Deploy of the site');
        expect(item).toContain('How the site is deployed.\n\n## steps.md\n\nRun the release job.');
        expect(fs.existsSync(memoryPageFile(sandbox.dataDir, '_global', 'imported/codex/memory_summary.md'))).toBe(false);
        expect(fs.existsSync(memoryPageFile(sandbox.dataDir, '_global', 'imported/codex/raw_memories.md'))).toBe(false);
        expect(Object.keys(JSON.parse(fs.readFileSync(path.join(memoryFolder(sandbox.dataDir), 'imports.json'), 'utf8')))
          .sort()).toEqual([
          path.join(memories, 'MEMORY.md'), path.join(memories, 'rollout_summaries', '2026-03-04T05-06-07-ab12-deploy.md'),
          topic,
        ].sort());
      });
    });
});
