import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { generalSettings, settingsDump } from '../../helpers/db';
import { finishedClaudeSession } from '../../services/agents/sessions';
import { workFolder } from '../../services/sandbox/sandbox';

test.describe('Settings: OK and Cancel', () => {
  test('SET-23 · OK saves every drafted page at once and closes', cases('SET-23'), async ({ sandbox, settings }) => {
    await settings.open('Tiles');
    await settings.tiles.view('TwoRows').click();
    await settings.goTo('Folders');
    const pin = await settings.folders.pinned.click();
    const folder = pin.detail as string;
    expect(generalSettings(sandbox)?.subscription_view ?? null).toBeNull();

    await settings.ok.click();
    await settings.waitClosed();
    await expect.poll(() => generalSettings(sandbox)).toMatchObject({ subscription_view: 'icons', pinned_folder: folder });
  });

  test.describe('with a finished session', () => {
    test.use({ agents: ['claude'] });

    test('SET-25 · Cancel drops every drafted page', cases('SET-25'), async ({ card, hub, sandbox, settings }) => {
      const siteA = workFolder(sandbox, 'site-a');
      const sessionId = await finishedClaudeSession(sandbox, hub, siteA, 'Site A layout');
      // The card reads the finished sessions (and so their folders) while it is open.
      await card.open();
      await card.recent(sessionId).waitFor({ state: 'visible', timeoutMs: 20_000 });
      const saved = settingsDump(sandbox);

      await test.step('two pages drafted, then Cancel: nothing saved', async () => {
        await settings.open('Tiles');
        await settings.tiles.view('List').click();
        await settings.goTo('History');
        const row = settings.historyFolders.folder(siteA);
        await row.waitFor({ state: 'visible', timeoutMs: 15_000 });
        await row.byId('pinned').click();
        await row.waitFor({ match: { 'model.IsPinned': true } });
        expect((await settings.apply.query())?.enabled).toBe(true);

        await settings.cancel.click();
        await settings.waitClosed();
        expect(settingsDump(sandbox)).toEqual(saved);
      });

      await test.step('opened again: the saved choices, nothing to apply', async () => {
        await settings.open('Tiles');
        expect((await settings.tiles.view('auto').query())?.isChecked).toBe(true);
        expect((await settings.tiles.view('List').query())?.isChecked).toBe(false);
        await settings.goTo('History');
        await settings.historyFolders.folder(siteA).waitFor({ match: { 'model.IsPinned': false } });
        expect((await settings.apply.query())?.enabled).toBe(false);
      });
    });
  });
});
