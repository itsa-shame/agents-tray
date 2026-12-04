import { savedLanguage } from '../lib/db';
import { expect, test } from '../lib/fixtures';

test.describe('settings', () => {
  test('SET: a language chosen in the settings is saved on OK', async ({ app, sandbox }) => {
    const menu = await app.tray.menu();
    expect(menu.map((item) => item.text)).toContain('Settings…');

    await app.tray.invoke(['Settings…']);
    const settings = await app.waitForWindow('settings');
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
});
