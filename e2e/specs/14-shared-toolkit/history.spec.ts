import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import type { ToolkitPage } from '../../pages/settings/toolkit-page';
import { CLIENT } from '../../services/clients';
import type { Sandbox } from '../../services/sandbox/sandbox';
import {
  addClaudeServer, codexConfig, mainFolders, readSkill, setClaudeServerEnv, writeSkill,
} from '../../services/toolkit/toolkit-files';

const SLOW = { timeoutMs: 30_000 } as const;
const POLL = { timeout: 30_000 } as const;

/** Opens the Toolkit page and turns the toolkit on over the main Claude and Codex folders. */
async function turnOn(page: ToolkitPage, open: () => Promise<unknown>): Promise<void> {
  await open();
  await page.subscription('main').waitFor({ state: 'visible' });
  await page.turnOn();
}

/** Writes a skill into Claude's folder and waits until the toolkit carried it into Codex's. */
async function editInClaude(sandbox: Sandbox, name: string, body: string): Promise<void> {
  const folders = mainFolders(sandbox);
  writeSkill(folders.claude, name, body);
  await expect.poll(() => readSkill(folders.codex, name), POLL).toContain(body);
}

test.describe('Shared toolkit: the history of its changes', () => {
  test.skip(!CLIENT.settingsPages.includes('Toolkit'), 'this client has no Toolkit page yet');
  test.use({ agents: ['claude', 'codex'] });

  test('KIT-08 · every change is listed, newest first, with its diff', cases('KIT-08'),
    async ({ sandbox, settings }) => {
      writeSkill(mainFolders(sandbox).claude, 'review', 'Review the diff.');
      const page = settings.toolkit;
      await settings.open('Toolkit');
      await page.historyEmpty.waitFor({ state: 'visible', ...SLOW });
      await turnOn(page, () => Promise.resolve());

      await test.step('the first merge is the first change, from the folder that held the skill', async () => {
        expect((await page.waitHistory('page', 1)).map((row) => row.text)).toEqual(['First merge · from Main (Claude)']);
      });

      await test.step('an edit in Claude\'s folder is the newest change, from Main (Claude)', async () => {
        await editInClaude(sandbox, 'review', 'Review the diff twice.');
        expect((await page.waitHistory('page', 2)).map((row) => row.text))
          .toEqual(['Changed in a subscription · from Main (Claude)', 'First merge · from Main (Claude)']);
      });

      await test.step('All changes… opens the newest with its diff and what an undo puts back', async () => {
        await page.historyAll.click();
        await page.sheet.waitOpen('toolkit-history');
        const lines = await page.waitDiffLine('+ Review the diff twice.');
        expect(lines[0]).toBe('SKILL.md — changed');
        expect(lines).toContain('− Review the diff.');
        await expect.poll(async () => (await page.undoText.query())?.text, POLL).toBe('Undo puts back: skill review');
        expect((await page.undo.query())?.enabled).toBe(true);
      });

      await test.step('Only this entry narrows the list to the skill\'s changes, All entries widens it', async () => {
        await page.narrow.click();
        await page.filter.waitFor({ text: 'Changes of skill review', ...SLOW });
        expect(await page.waitHistory('sheet', 2)).toHaveLength(2);
        await page.widen.click();
        await page.filter.waitFor({ state: 'hidden', ...SLOW });
        await page.sheet.dismiss('toolkit-history');
      });
    });

  test('KIT-09 · a version put back reaches every folder and is a change of its own', cases('KIT-09'),
    async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'review', 'Review the diff.');
      const page = settings.toolkit;
      await turnOn(page, () => settings.open('Toolkit'));
      await editInClaude(sandbox, 'review', 'Review the diff twice.');
      const [, merge] = await page.waitHistory('page', 2);

      await page.historyAll.click();
      await page.sheet.waitOpen('toolkit-history');
      await page.change(merge.id).click();
      await page.waitDiffLine('+ Review the diff.');
      await page.restore.click();

      await page.historyNote.waitFor({ text: 'Restored in every connected folder.', ...SLOW });
      await expect.poll(() => readSkill(folders.codex, 'review'), POLL).not.toContain('twice');
      expect(readSkill(folders.claude, 'review')).not.toContain('twice');
      expect((await page.waitHistory('sheet', 3))[0].text).toBe('Version restored');
      await page.sheet.dismiss('toolkit-history');
    });

  test('KIT-10 · an undo puts back what it can and leaves what changed again', cases('KIT-10'),
    async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'review', 'Review the diff.');
      writeSkill(folders.claude, 'notes', 'Keep notes.');
      const page = settings.toolkit;
      await turnOn(page, () => settings.open('Toolkit'));

      // One pass takes both edits: they are made within its quiet two seconds.
      writeSkill(folders.claude, 'review', 'Review the diff twice.');
      writeSkill(folders.claude, 'notes', 'Keep short notes.');
      await expect.poll(() => readSkill(folders.codex, 'notes'), POLL).toContain('short');
      await expect.poll(() => readSkill(folders.codex, 'review'), POLL).toContain('twice');
      await page.waitHistory('page', 2);
      writeSkill(folders.codex, 'review', 'Review it three times.');
      await expect.poll(() => readSkill(folders.claude, 'review'), POLL).toContain('three times');
      const [, both] = await page.waitHistory('page', 3);

      await page.historyAll.click();
      await page.sheet.waitOpen('toolkit-history');
      await page.change(both.id).click();
      await expect.poll(async () => (await page.undoText.query())?.text ?? '', POLL)
        .toContain('Changed again later, left as it is: skill review');
      await page.undo.waitFor({ state: 'enabled', ...SLOW });
      await page.undo.click();

      await page.historyNote.waitFor({ text: 'Undone. Left as they are: skill review', ...SLOW });
      await expect.poll(() => readSkill(folders.codex, 'notes'), POLL).not.toContain('short');
      expect(readSkill(folders.claude, 'notes')).not.toContain('short');
      expect(readSkill(folders.claude, 'review')).toContain('three times');
      await page.sheet.dismiss('toolkit-history');
    });

  test('KIT-11 · an MCP server\'s variable shows as changed, never its value', cases('KIT-11'),
    async ({ sandbox, settings }) => {
      addClaudeServer(sandbox, 'files', 'npx', ['-y', 'server-files']);
      setClaudeServerEnv(sandbox, 'files', { API_KEY: 'first-secret-1234' });
      const page = settings.toolkit;
      await turnOn(page, () => settings.open('Toolkit'));

      setClaudeServerEnv(sandbox, 'files', { API_KEY: 'second-secret-5678' });
      await expect.poll(() => codexConfig(sandbox), POLL).toContain('second-secret-5678');
      await page.waitHistory('page', 2);
      await page.historyAll.click();
      await page.sheet.waitOpen('toolkit-history');
      await page.entry('servers/files').waitFor({ state: 'visible', ...SLOW });
      const lines = await page.waitDiffLine('settings — changed');

      expect(lines.some((line) => line.startsWith('−   API_KEY: ••••'))).toBe(true);
      expect(lines.some((line) => line.startsWith('+   API_KEY: ••••'))).toBe(true);
      expect(lines).toContain('Claude\'s own settings (values hidden) — changed');
      expect(lines.join('\n')).not.toContain('secret');
      await page.sheet.dismiss('toolkit-history');
    });

  test('KIT-12 · turning off keeps the history; clearing it empties the list', cases('KIT-12'),
    async ({ sandbox, settings }) => {
      writeSkill(mainFolders(sandbox).claude, 'review', 'Review the diff.');
      const page = settings.toolkit;
      await turnOn(page, () => settings.open('Toolkit'));

      await page.enable.click();
      await page.enable.waitFor({ match: { isChecked: false } });
      const [off, merge] = await page.waitHistory('page', 2);
      expect(off.text).toBe('Toolkit turned off');

      await page.historyAll.click();
      await page.sheet.waitOpen('toolkit-history');
      await page.change(merge.id).click();
      await page.waitDiffLine('+ Review the diff.');
      expect((await page.restore.query())?.enabled).toBe(false);
      expect((await page.undo.query())?.enabled).toBe(false);
      await page.sheet.dismiss('toolkit-history');

      await page.historyClear.click();
      await page.sheet.waitOpen('toolkit-clear');
      await page.clearHistory.click();
      await page.sheet.waitClosed('toolkit-clear');
      await page.historyEmpty.waitFor({ state: 'visible', ...SLOW });
      expect(await page.historyRows('page')).toEqual([]);
    });
});
