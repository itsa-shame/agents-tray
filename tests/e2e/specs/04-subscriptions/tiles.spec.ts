import { claudeStatusLine } from '../../data/claude';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { runCli } from '../../services/sandbox/commands';

const TILE_TIMEOUT_MS = 20_000;
const HOUR = 3600;
const DAY = 86_400;

test.describe('Subscriptions: the tiles', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('SUB-01 · a tile per subscription, in the agents\' order; a click selects a tile and names it on the launch line',
    cases('SUB-01', 'SUB-14'), async ({ card }) => {
      await card.open();
      await card.tile('antigravity').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });

      await test.step('SUB-01: one tile per subscription, the default selected', async () => {
        const tiles = await card.tiles();
        expect(tiles.map((tile) => tile['Row.Id'])).toEqual(['main', 'codex', 'antigravity']);
        expect(tiles.map((tile) => tile['Row.Name'])).toEqual(['Main', 'Main', 'Main']);
        // The default is Claude's main subscription, selected when the card opens.
        expect(tiles.map((tile) => tile['Row.IsDefault'])).toEqual([true, false, false]);
        expect(tiles.map((tile) => tile.IsSelected)).toEqual([true, false, false]);
        expect((await card.addSubscription.query())?.tooltip).toBe('Add subscription');
        expect((await card.viewMenu.query())?.tooltip).toBe('View');
        expect(tiles[0]['Row.Tooltip']).toMatch(/^Main/);
      });

      await test.step('SUB-14: the selection moves, the launch line follows, the card keeps its height', async () => {
        const height = (await card.info())?.height;
        for (const [id, launch] of [['codex', 'Codex · Main'], ['antigravity', 'Antigravity · Main'], ['main', 'Claude · Main']]) {
          await card.tile(id).click();
          await card.tile(id).waitFor({ match: { 'model.IsSelected': true } });
          await card.launchName.waitFor({ text: launch });
          expect((await card.tiles()).filter((tile) => tile.IsSelected).map((tile) => tile['Row.Id'])).toEqual([id]);
        }
        expect((await card.info())?.height).toBe(height);
      });
    });

  test('SUB-09 · the limit rings, the details and the tooltip show the windows the status line reported', cases('SUB-09'),
    async ({ card, sandbox }) => {
      await card.open();
      await card.tile('main').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });

      await test.step('the status line\'s windows reach the rings, the tooltip and the details', async () => {
        // Claude pipes its state to the status line, which the app's CLI records for the subscription.
        const fed = await runCli(sandbox, ['statusline'],
          claudeStatusLine({ used: 41, resetsIn: 3 * HOUR + 20 * 60 + 30 }, { used: 22, resetsIn: 4 * DAY + HOUR }));
        expect(fed.status).toBe(0);
        await card.tile('main').waitFor({ match: { 'model.RingsText': '41% · 22%' }, timeoutMs: TILE_TIMEOUT_MS });
        expect((await card.tileModel('main'))?.['Row.Tooltip']).toContain('5-hour 41% · Weekly 22%');
        await card.tile('main').click();
        const details = await card.details('main').waitFor({ contains: 'resets in 3h 20m' });
        expect(details?.texts).toEqual(expect.arrayContaining(['5-hour', '41%', 'resets in 3h 20m', 'Weekly', '22%',
          'resets in 4d']));
      });

      await test.step('a window whose reset has passed reads "reset", and the tooltip follows', async () => {
        await runCli(sandbox, ['statusline'], claudeStatusLine({ used: 41, resetsIn: -60 }, { used: 22, resetsIn: 4 * DAY }));
        await card.tile('main').waitFor({ match: { 'model.RingsText': '0% · 22%' }, timeoutMs: TILE_TIMEOUT_MS });
        expect((await card.tileModel('main'))?.['Row.Tooltip']).toContain('5-hour 0%');
        await card.details('main').waitFor({ contains: 'reset' });
      });
    });
});
