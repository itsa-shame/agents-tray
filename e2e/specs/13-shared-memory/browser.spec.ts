import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { MemoryBrowserWindow } from '../../pages/memory/memory-browser-window';
import { memoryFolder, memoryPageFile, writeClaudeNotes } from '../../services/memory/memory-tools';

const SLOW = { timeoutMs: 30_000 } as const;
const SQL = 'memory-page:site/imported/claude/sql-style.md';
const RELEASE = 'memory-page:site/imported/claude/release-plan.md';

test.describe('Shared memory: the browser', () => {

  test.use({ memoryStore: true, agents: ['claude'] });

  test('MEM-10 · the browser lists the pages with who and when, searches, sorts, opens and edits them', cases('MEM-10'),
    async ({ app, sandbox, settings }) => {
      writeClaudeNotes(path.join(sandbox.home, '.claude'), path.join(sandbox.home, 'Projects', 'site'), [
        { file: 'sql-style', type: 'feedback', description: 'Write SQL in lowercase', body: 'Пиши sql строчными.' },
        { file: 'release-plan', type: 'project', description: 'What ships next', body: 'The API first.' },
      ]);
      await settings.open('Memory');
      const page = settings.memory;
      const browse = settings.window.byId('memory-browse');
      const browser = new MemoryBrowserWindow(app);

      await test.step('off: the browser is not offered', async () => {
        await page.state.waitFor({ text: 'off' });
        expect((await browse.query())?.visible ?? false).toBe(false);
      });

      await test.step('an empty store says so', async () => {
        await page.enable.click();
        await page.state.waitFor({ text: 'running', ...SLOW });
        await browse.click();
        await browser.waitOpen();
        await browser.empty.waitFor({ text: 'The memory is empty.', ...SLOW });
      });

      await test.step('imported notes are listed with who added them, after Refresh', async () => {
        await page.importFind.click();
        for (const type of ['feedback', 'project']) {
          const row = page.importRow('claude', 'site', type);
          await row.waitFor({ ...SLOW });
          await row.click();
        }
        await page.importRun.click();
        await page.importDone.waitFor({ text: 'Imported: written 2, unchanged 0.', ...SLOW });
        await browser.refresh.click();

        await browser.count.waitFor({ text: '2 of 2 pages', ...SLOW });
        expect((await browser.rows()).sort()).toEqual([RELEASE, SQL]);
      });

      await test.step('the store\'s own report is listed and counted only while its box is ticked', async () => {
        const report = memoryPageFile(sandbox.dataDir, 'site', '_lint/report.md');
        fs.mkdirSync(path.dirname(report), { recursive: true });
        fs.writeFileSync(report, '---\ntitle: Lint report\nkind: lint-report\n---\n\nNo findings.\n');
        await browser.refresh.click();
        await browser.upkeep.click();
        await browser.count.waitFor({ text: '3 of 3 pages', ...SLOW });
        expect(await browser.rows()).toContain('memory-page:site/_lint/report.md');

        await browser.upkeep.click();
        await browser.count.waitFor({ text: '2 of 2 pages', ...SLOW });
        expect((await browser.rows()).sort()).toEqual([RELEASE, SQL]);
      });

      await test.step('sorted by title', async () => {
        await browser.sort.select('Title');
        await expect.poll(() => browser.rows()).toEqual([RELEASE, SQL]);
      });

      await test.step('a search in the text, also inside a word, leaves the page that has it', async () => {
        await browser.search.fill('СТРОЧН');
        await browser.count.waitFor({ text: '1 of 2 pages', ...SLOW });
        expect(await browser.rows()).toEqual([SQL]);

        await browser.search.fill('nothing like it');
        await browser.empty.waitFor({ text: 'No page matches.', ...SLOW });
        await browser.search.fill('');
        await browser.count.waitFor({ text: '2 of 2 pages', ...SLOW });
      });

      await test.step('a page opens with who added it, when, and its text', async () => {
        await browser.row('site', 'imported/claude/sql-style.md').click();

        await browser.markdown.waitFor({ state: 'visible', ...SLOW });
        expect((await browser.body.query())?.visible ?? false).toBe(false);
        await browser.mode.click();
        await browser.body.waitFor(SLOW);
        await expect.poll(async () => (await browser.body.query())?.text ?? '').toContain('Пиши sql строчными.');
        expect((await browser.title.query())?.text).toBe('sql-style');
        expect((await browser.added.query())?.text).toMatch(/^\d{2}\.\d{2}\.\d{4} \d{2}:\d{2} · import of Claude's notes$/);
      });

      const file = memoryPageFile(sandbox.dataDir, 'site', 'imported/claude/sql-style.md');
      await test.step('an edit is saved with the page\'s own title and tags, its author the user', async () => {
        await browser.edit.click();
        await browser.editor.waitFor(SLOW);
        expect((await browser.save.query())?.enabled).toBe(false);
        await browser.editor.fill('Пиши SQL строчными, всегда.');
        await browser.save.click();

        await expect.poll(async () => (await browser.added.query())?.text ?? '', { timeout: 30_000 }).toMatch(/· you$/);
        const text = fs.readFileSync(file, 'utf8');
        expect(text).toContain('title: sql-style');
        expect(text).toContain('tags: [claude-memory, feedback]');
        expect(text).toContain('Пиши SQL строчными, всегда.');
        expect(fs.readFileSync(path.join(memoryFolder(sandbox.dataDir), 'writes.jsonl'), 'utf8')).toContain('"agent":"user"');
      });

      await test.step('a page changed meanwhile is not replaced until Save over it', async () => {
        await browser.edit.click();
        await browser.editor.fill('Моя правка');
        fs.writeFileSync(file, fs.readFileSync(file, 'utf8').replace('всегда', 'иногда'));
        await browser.save.click();

        await browser.saveOver.waitFor({ state: 'visible', ...SLOW });
        expect(fs.readFileSync(file, 'utf8')).toContain('иногда');
        await browser.saveOver.click();
        await browser.edit.waitFor({ state: 'visible', ...SLOW });
        expect(fs.readFileSync(file, 'utf8')).toContain('Моя правка');
      });
    });

  test('MEM-11 · the close button and another page ask before an edit is dropped', cases('MEM-11'),
    async ({ app, sandbox, settings }) => {
      await settings.open('Memory');
      await settings.memory.enable.click();
      await settings.memory.state.waitFor({ text: 'running', ...SLOW });
      const [ports, zone] = ['facts/ports.md', 'facts/zone.md'].map((page) => memoryPageFile(sandbox.dataDir, 'site', page));
      fs.mkdirSync(path.dirname(ports!), { recursive: true });
      fs.writeFileSync(ports!, '---\ntitle: Ports\nkind: fact\n---\n\n8080\n');
      fs.writeFileSync(zone!, '---\ntitle: Zone\nkind: fact\n---\n\nUTC\n');
      await settings.window.byId('memory-browse').click();
      const browser = await new MemoryBrowserWindow(app).waitOpen();
      await browser.row('site', 'facts/ports.md').waitFor(SLOW);
      await browser.row('site', 'facts/ports.md').click();
      await browser.edit.waitFor({ state: 'visible', ...SLOW });
      await browser.edit.click();
      await browser.editor.fill('9090');

      const asked = async (answer: string): Promise<void> => {
        expect((await app.dialogs.waitFor()).title).toBe('Drop the changes?');
        await app.dialogs.answer(answer);
      };

      await test.step('another page: Cancel keeps the page and the edited text', async () => {
        await browser.row('site', 'facts/zone.md').click();
        await asked('Cancel');
        expect((await browser.title.query())?.text).toBe('Ports');
        expect((await browser.editor.query())?.text).toContain('9090');
      });

      await test.step('the close button: Cancel keeps the window and the edited text', async () => {
        await browser.window.close();
        await asked('Cancel');
        expect(await app.windowNames()).toContain('memory-browser');
        expect((await browser.editor.query())?.text).toContain('9090');
      });

      await test.step('the close button: Drop closes the window, the page stays as it was', async () => {
        await browser.window.close();
        await asked('Drop');
        await expect.poll(() => app.windowNames()).not.toContain('memory-browser');
        expect(fs.readFileSync(ports!, 'utf8')).toContain('8080');
      });

      await test.step('nothing edited: the close button closes at once', async () => {
        await settings.window.byId('memory-browse').click();
        await browser.waitOpen();
        await browser.window.close();
        await expect.poll(() => app.windowNames()).not.toContain('memory-browser');
      });
    });
});
