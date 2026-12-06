import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { savedHotkey } from '../../helpers/db';
import { CLIENT } from '../../services/clients';

test.describe('Settings: keyboard shortcuts', () => {
  test.skip(!CLIENT.globalHotkeys, `${CLIENT.head} has no global shortcuts (SettingsTree leaves the page out).`);

  test('SET-42 · a double click records a shortcut; OK saves it, and the shortcut opens and closes the card',
    cases('SET-42'), async ({ app, card, sandbox, settings }) => {
      await test.step('a double click records the chord; OK saves it', async () => {
        await settings.open('Shortcuts');
        const row = settings.shortcuts.shortcut('ToggleCard');
        await row.click({ taps: 2 });
        await row.waitFor({ match: { 'model.IsRecording': true, 'model.Keys': 'Press keys…' } });
        await app.hotkeys.record({ modifiers: 'Ctrl, Alt', key: 'K' });
        await row.waitFor({ match: { 'model.IsRecording': false, 'model.Keys': 'Ctrl+Alt+K' } });

        await settings.ok.click();
        await expect.poll(() => savedHotkey(sandbox, 'toggleCard')).toBe('Ctrl+Alt+K');
      });

      await test.step('the shortcut opens the card, and again closes it', async () => {
        const hidden = () => app.journal({ action: 'card-hidden' }).length;
        const hiddenBefore = hidden();
        await app.hotkeys.press('toggleCard');
        await app.waitForWindow('card');
        await card.settings.waitFor({ state: 'visible' });
        await app.hotkeys.press('toggleCard');
        await expect.poll(hidden).toBeGreaterThan(hiddenBefore);
      });
    });
});
