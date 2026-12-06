import { SETTINGS_TREE } from '../../data/settings-tree';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { savedLanguage } from '../../helpers/db';
import type { NavRow } from '../../pages/settings/settings-window';

test.describe('Settings: the window, the tree and the search', () => {
  test('SET-01 · Settings… in the tray menu opens the settings window, Apply greyed out; a language chosen is saved on OK',
    cases('SET-01'), async ({ app, sandbox, settings }) => {
      await test.step('the tray menu has Settings…, which opens the window with Apply greyed out', async () => {
        const menu = await app.tray.menu();
        expect(menu.map((item) => item.text)).toContain('Settings…');
        await app.tray.invoke(['Settings…']);
        await settings.attach();
        expect((await settings.info())?.title).toBe('Settings');
        expect((await settings.apply.query())?.enabled).toBe(false);
      });

      await test.step('a language chosen is saved on OK; the journal holds every step', async () => {
        await settings.goTo('Language');
        await settings.language.select.waitFor({ state: 'visible' });
        await settings.language.select.select('Ru');
        await settings.ok.click();

        await expect.poll(() => savedLanguage(sandbox)).toBe('ru');
        await expect.poll(() => app.journal({ kind: 'window', window: 'settings' }).map((entry) => entry.action))
          .toEqual(['opened', 'closed']);
        expect(app.engineActions()).toEqual([
          'click settings:settings-nav:Language',
          'select settings:settings-language',
          'click settings:select-option:Ru',
          'click settings:settings-ok',
        ]);
      });
    });

  test('SET-10 · the tree holds the pages this OS offers, in order; each opens with its title in the breadcrumbs',
    cases('SET-10'), async ({ settings }) => {
      await settings.open('Language');
      const rows = await settings.treeRows();
      expect(rows.map((row) => row.page)).toEqual(SETTINGS_TREE);

      let section: NavRow | undefined;
      for (const row of rows) {
        if (row.depth === 0) section = row;
        await settings.goTo(row.page);
        await settings.crumbPage.waitFor({ text: row.title });
        const sectionCrumb = await settings.crumbSection.query();
        if (row.depth === 0) {
          expect(sectionCrumb?.visible ?? false, row.page).toBe(false);
        } else {
          expect(sectionCrumb?.text, row.page).toBe(section?.title);
        }
      }
    });

  test('SET-14 · a search keeps the pages with a hit, selects the first and marks the hit', cases('SET-14'), async ({
    installations, settings,
  }) => {
    await settings.open('Language');
    await settings.search.fill('freeze');

    await expect.poll(async () => (await settings.treeRows()).map((row) => row.page)).toEqual(['Agents', 'Versions']);
    const rows = await settings.treeRows();
    expect(rows.find((row) => row.page === 'Versions')?.selected).toBe(true);
    await settings.crumbPage.waitFor({ text: 'Installations' });
    expect((await installations.updatesTitle.query())?.isMatch).toBe(true);
  });
});
