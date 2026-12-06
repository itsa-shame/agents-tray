import { Card } from '../lib/card';
import { generalSettings, querySettings, savedLanguage } from '../lib/db';
import { expect, test } from '../lib/fixtures';
import type { AppWindow } from '../lib/locator';
import { isMac, isWindows } from '../lib/paths';
import { finishedClaudeSession, workFolder } from '../lib/sessions';
import { Settings } from '../lib/settings';

/** The settings tree on this OS (SettingsTree): Windows has Windows Terminal and the shortcuts, Linux its terminal app. */
const TREE: readonly string[] = [
  'Appearance', 'Language', 'Tiles', 'System',
  'Agents', 'Subscriptions', 'Versions', 'Configurations',
  'Launch', 'Folders', ...(isWindows ? ['Terminal'] : isMac ? [] : ['TerminalApp']),
  'History', ...(isWindows ? ['Shortcuts'] : []),
];

interface NavRow {
  readonly page: string;
  readonly title: string;
  readonly depth: number;
  readonly selected: boolean;
}

/** The tree's rows as shown, top to bottom. */
async function treeRows(window: AppWindow): Promise<NavRow[]> {
  const rows = await window.byId('settings-nav:*').queryAll();
  return rows.filter((row) => row.visible)
    .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
    .map((row) => ({
      page: (row.id ?? '').replace('settings-nav:', ''),
      title: row.model?.Title as string,
      depth: row.model?.Depth as number,
      selected: row.model?.IsSelected as boolean,
    }));
}

/** general_settings and history_folders as a dump, to compare before and after. */
function settingsDump(sandbox: Parameters<typeof generalSettings>[0]): unknown {
  return {
    general: querySettings(sandbox, 'select * from general_settings gs'),
    folders: querySettings(sandbox, 'select * from history_folders hf order by hf.folder, hf.kind'),
  };
}

test.describe('Settings', () => {
  test('SET-01: Settings… in the tray menu opens the settings window, Apply greyed out; a language chosen is saved on OK', async ({
    app, sandbox,
  }) => {
    const menu = await app.tray.menu();
    expect(menu.map((item) => item.text)).toContain('Settings…');

    await app.tray.invoke(['Settings…']);
    const settings = await app.waitForWindow('settings');
    expect((await app.windows()).find((window) => window.name === 'settings')?.title).toBe('Settings');
    expect((await settings.byId('settings-apply').query())?.enabled).toBe(false);
    await settings.byId('settings-nav:Language').click();
    const language = settings.byId('settings-language');
    await language.waitFor({ state: 'visible' });
    await language.select('Ru');
    await settings.byId('settings-ok').click();

    await expect.poll(() => savedLanguage(sandbox)).toBe('ru');
    await expect.poll(() => app.client.journal
      .filter((entry) => entry.kind === 'window' && entry.window === 'settings')
      .map((entry) => entry.action)).toEqual(['opened', 'closed']);
    expect(app.engineActions()).toEqual([
      'click settings:settings-nav:Language',
      'select settings:settings-language',
      'click settings:select-option:Ru',
      'click settings:settings-ok',
    ]);
  });

  test('SET-10: the tree holds the pages this OS offers, in order; each opens with its title in the breadcrumbs', async ({
    app,
  }) => {
    const settings = await Settings.open(app, 'Language');
    const rows = await treeRows(settings.window);
    expect(rows.map((row) => row.page)).toEqual(TREE);

    let section: NavRow | undefined;
    for (const row of rows) {
      if (row.depth === 0) section = row;
      await settings.byId(`settings-nav:${row.page}`).click();
      await settings.byId('settings-crumb-page').waitFor({ text: row.title });
      const sectionCrumb = await settings.byId('settings-crumb-section').query();
      if (row.depth === 0) {
        expect(sectionCrumb?.visible ?? false, row.page).toBe(false);
      } else {
        expect(sectionCrumb?.text, row.page).toBe(section?.title);
      }
    }
  });

  test('SET-14: a search keeps the pages with a hit, selects the first and marks the hit', async ({ app }) => {
    const settings = await Settings.open(app, 'Language');
    await settings.byId('settings-search').fill('freeze');

    await expect.poll(async () => (await treeRows(settings.window)).map((row) => row.page)).toEqual(['Agents', 'Versions']);
    const rows = await treeRows(settings.window);
    expect(rows.find((row) => row.page === 'Versions')?.selected).toBe(true);
    await settings.byId('settings-crumb-page').waitFor({ text: 'Installations' });
    expect((await settings.byId('versions-updates-title').query())?.isMatch).toBe(true);
  });

  test('SET-23: OK saves every drafted page at once and closes', async ({ app, sandbox }) => {
    const settings = await Settings.open(app, 'Tiles');
    await settings.byId('tiles-view:TwoRows').click();
    await settings.byId('settings-nav:Folders').click();
    const pin = await settings.byId('folders-pinned').click();
    const folder = pin.detail as string;
    expect(generalSettings(sandbox)?.subscription_view ?? null).toBeNull();

    await settings.ok.click();
    await expect.poll(async () => (await app.windows()).map((window) => window.name)).not.toContain('settings');
    await expect.poll(() => generalSettings(sandbox)).toMatchObject({ subscription_view: 'icons', pinned_folder: folder });
  });

  test.describe('with a finished session', () => {
    test.use({ agents: ['claude'] });

    test('SET-25: Cancel drops every drafted page', async ({ app, hub, sandbox }) => {
      const siteA = workFolder(sandbox, 'site-a');
      const sessionId = await finishedClaudeSession(sandbox, hub, siteA, 'Site A layout');
      // The card reads the finished sessions (and so their folders) while it is open.
      const card = await Card.open(app);
      await card.window.byId(`recent:${sessionId}`).waitFor({ state: 'visible', timeoutMs: 20_000 });
      const saved = settingsDump(sandbox);

      const settings = await Settings.open(app, 'Tiles');
      await settings.byId('tiles-view:List').click();
      await settings.byId('settings-nav:History').click();
      const row = settings.byId(`history-folder:${siteA}`);
      await row.waitFor({ state: 'visible', timeoutMs: 15_000 });
      await row.byId('pinned').click();
      await row.waitFor({ match: { 'model.IsPinned': true } });
      expect((await settings.apply.query())?.enabled).toBe(true);

      await settings.cancel.click();
      await expect.poll(async () => (await app.windows()).map((window) => window.name)).not.toContain('settings');
      expect(settingsDump(sandbox)).toEqual(saved);

      // Opened again: the saved choices, nothing to apply.
      const again = await Settings.open(app, 'Tiles');
      expect((await again.byId('tiles-view:auto').query())?.isChecked).toBe(true);
      expect((await again.byId('tiles-view:List').query())?.isChecked).toBe(false);
      await again.byId('settings-nav:History').click();
      await again.byId(`history-folder:${siteA}`).waitFor({ match: { 'model.IsPinned': false } });
      expect((await again.apply.query())?.enabled).toBe(false);
    });
  });

  test.describe('keyboard shortcuts', () => {
    test.skip(!isWindows, 'Global shortcuts are a Windows feature (SettingsTree leaves the page out elsewhere).');

    test('SET-42: a double click records a shortcut; OK saves it, and the shortcut opens and closes the card', async ({
      app, sandbox,
    }) => {
      const settings = await Settings.open(app, 'Shortcuts');
      const row = settings.byId('shortcut:ToggleCard');
      await row.click({ taps: 2 });
      await row.waitFor({ match: { 'model.IsRecording': true, 'model.Keys': 'Press keys…' } });
      await app.hotkeys.record({ modifiers: 'Ctrl, Alt', key: 'K' });
      await row.waitFor({ match: { 'model.IsRecording': false, 'model.Keys': 'Ctrl+Alt+K' } });

      await settings.ok.click();
      await expect.poll(() => querySettings<{ action: string; hotkey: string }>(sandbox,
        'select h.action, h.hotkey from hotkeys h where h.action = ?', 'toggleCard'))
        .toEqual([{ action: 'toggleCard', hotkey: 'Ctrl+Alt+K' }]);

      const hidden = () => app.client.journal.filter((entry) => entry.action === 'card-hidden').length;
      const hiddenBefore = hidden();
      await app.hotkeys.press('toggleCard');
      await app.waitForWindow('card');
      await app.window('card').byId('card-settings').waitFor({ state: 'visible' });
      await app.hotkeys.press('toggleCard');
      await expect.poll(hidden).toBeGreaterThan(hiddenBefore);
    });
  });
});
