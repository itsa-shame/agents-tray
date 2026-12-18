import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { sharedToolkit } from '../../helpers/db';
import { CLIENT } from '../../services/clients';
import {
  backupFolders, mainFolders, readSkill, removeSkill, skillNames, writeSkill,
} from '../../services/toolkit/toolkit-files';

/** A pass follows a change within seconds (two quiet seconds, then the pass). */
const PASS = { timeout: 30_000 } as const;
const SLOW = { timeoutMs: 30_000 } as const;

test.describe('Shared toolkit: keeping the folders in step', () => {
  test.skip(!CLIENT.settingsPages.includes('Toolkit'), 'this client has no Toolkit page yet');
  test.use({ agents: ['claude', 'codex'] });

  test('KIT-03 · a change in one folder reaches the others: added, changed, removed', cases('KIT-03'),
    async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'notes', 'Keep notes.');
      await settings.open('Toolkit');
      const page = settings.toolkit;
      await page.turnOn();
      await expect.poll(() => skillNames(folders.codex), PASS).toEqual(['notes']);

      await test.step('a skill made in Codex\'s folder appears in Claude\'s', async () => {
        writeSkill(folders.codex, 'tests', 'Write tests first.');
        await expect.poll(() => readSkill(folders.claude, 'tests'), PASS).toContain('Write tests first.');
        await page.counts.waitFor({ contains: 'skills: 2', ...SLOW });
      });

      await test.step('a change in Claude\'s folder reaches Codex\'s', async () => {
        writeSkill(folders.claude, 'notes', 'Keep short notes.');
        await expect.poll(() => readSkill(folders.codex, 'notes'), PASS).toContain('Keep short notes.');
      });

      await test.step('a skill removed from Codex\'s folder goes from Claude\'s, its last text kept in a backup', async () => {
        const before = backupFolders(sandbox).length;
        removeSkill(folders.codex, 'notes');
        await expect.poll(() => skillNames(folders.claude), PASS).toEqual(['tests']);
        expect(backupFolders(sandbox).length).toBeGreaterThan(before);
        expect((await page.conflicts.query())?.visible ?? false).toBe(false);
      });
    });

  test('KIT-04 · a conflict after the merge waits on the page with a dot in the tree, Resolve settles it',
    cases('KIT-04'), async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'review', 'Review the diff.');
      await settings.open('Toolkit');
      const page = settings.toolkit;
      await page.turnOn();
      await expect.poll(() => readSkill(folders.codex, 'review'), PASS).toContain('Review the diff.');

      await test.step('both folders change the same skill: a conflict, each keeps its own text', async () => {
        writeSkill(folders.claude, 'review', 'Review the tests too.');
        writeSkill(folders.codex, 'review', 'Review the docs too.');
        await page.conflicts.waitFor({ state: 'visible', ...SLOW });
        expect((await page.conflictsList.query())?.text).toBe('skill review');
        await settings.nav('Toolkit').waitFor({ match: { 'model.HasMark': true } });
        expect(readSkill(folders.claude, 'review')).toContain('Review the tests too.');
        expect(readSkill(folders.codex, 'review')).toContain('Review the docs too.');
      });

      await test.step('Resolve: no steps, Apply after the choice; both folders hold it, the dot goes', async () => {
        await page.resolve.click();
        await page.sheet.waitOpen('toolkit-merge');
        expect(await page.sheet.step('Conflicts').query()).toBeNull();
        expect((await page.sheet.next.query())?.enabled).toBe(false);
        await page.choose('skills/review', 'Main (Codex)');
        await page.next();
        await page.sheet.waitClosed('toolkit-merge');
        await expect.poll(() => readSkill(folders.claude, 'review'), PASS).toContain('Review the docs too.');
        await page.conflicts.waitFor({ state: 'hidden', ...SLOW });
        await settings.nav('Toolkit').waitFor({ match: { 'model.HasMark': false } });
      });
    });

  test('KIT-05 · a subscription taken off keeps its entries; connected again, its merge brings what it missed',
    cases('KIT-05'), async ({ sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'notes', 'Keep notes.');
      await settings.open('Toolkit');
      const page = settings.toolkit;
      await page.turnOn();
      await expect.poll(() => skillNames(folders.codex), PASS).toEqual(['notes']);

      await test.step('Codex unticked: saved at once, it keeps its entries and gets no new one', async () => {
        await page.subscription('codex').click();
        await page.subscription('codex').waitFor({ match: { isChecked: false } });
        await expect.poll(() => sharedToolkit(sandbox, 'codex')).toBe(false);
        writeSkill(folders.claude, 'late', 'Came later.');
        await new Promise((resolve) => setTimeout(resolve, 5_000));
        expect(skillNames(folders.codex)).toEqual(['notes']);
      });

      await test.step('ticked again: its merge says nothing differs, Changes adds the skill, Connect', async () => {
        await page.subscription('codex').click();
        await page.sheet.waitOpen('toolkit-merge');
        expect((await page.sheet.title.query())?.text).toBe('Connect Main (Codex)');
        await page.noConflicts.waitFor({ state: 'visible', ...SLOW });
        await page.next();
        await page.changes.waitFor({ contains: 'added · skill late', ...SLOW });
        await page.next();
        await page.sheet.waitClosed('toolkit-merge');
        await page.subscription('codex').waitFor({ match: { isChecked: true }, ...SLOW });
        await expect.poll(() => readSkill(folders.codex, 'late'), PASS).toContain('Came later.');
      });
    });
});
