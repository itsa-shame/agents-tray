import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { finishedClaudeSession } from '../../services/agents/sessions';
import { workFolder } from '../../services/sandbox/sandbox';

/** The history window's least size (720 × 600 less the frame). */
const MIN_WIDTH = 700;
const MIN_HEIGHT = 580;

test.describe('Sessions: the history', () => {
  test.use({ agents: ['claude'] });

  test('HIS-01 · History opens the search window: tabs per folder, rows without a resume button; a click on a row resumes it',
    cases('HIS-01', 'HIS-05'), async ({ app, card, history, hub, sandbox }) => {
      const siteA = workFolder(sandbox, 'site-a');
      const siteB = workFolder(sandbox, 'site-b');
      const first = await finishedClaudeSession(sandbox, hub, siteA, 'Site A layout');
      const second = await finishedClaudeSession(sandbox, hub, siteB, 'Site B checkout');

      await card.open();
      await card.recent(second).waitFor({ state: 'visible', timeoutMs: 20_000 });
      await card.history.click();

      await test.step('HIS-01: a window of its own, about 720 × 600, titled "Search sessions"; the card hides', async () => {
        await history.waitOpen();
        const info = await history.info();
        expect(info?.title).toBe('Search sessions');
        expect(info?.width).toBeGreaterThanOrEqual(MIN_WIDTH);
        expect(info?.height).toBeGreaterThanOrEqual(MIN_HEIGHT);
        await expect.poll(() => app.journal({ action: 'card-hidden' }).length).toBeGreaterThan(0);
      });

      await test.step('HIS-01: All, then a tab per folder; the rows of both sessions, none with a resume button', async () => {
        await history.row(first).waitFor({ state: 'visible', timeoutMs: 15_000 });
        await history.row(second).waitFor({ state: 'visible' });
        expect((await history.loading.query())?.visible ?? false).toBe(false);
        const tabs = await history.tabs();
        expect(tabs[0]).toBe('history-tab:all');
        expect(tabs.slice(1).sort()).toEqual([`history-tab:${siteA}`, `history-tab:${siteB}`].sort());
        expect((await history.row(first).byId('resume').query())?.visible ?? false).toBe(false);
      });

      await test.step('HIS-05: the pin pins the row and resumes nothing', async () => {
        const row = history.row(first);
        await row.hover();
        await row.byId('pin').click();
        await row.waitFor({ match: { 'model.Row.IsPinned': true } });
        expect(hub.agentsOf('claude')).toHaveLength(2);
      });

      await test.step('HIS-05: a click on the row resumes the session in its folder, and the history closes', async () => {
        await history.row(first).byId('open').click();
        const resumed = await hub.nthAgent('claude', 2);
        expect(resumed.info.args).toEqual(['--resume', first]);
        expect(path.resolve(resumed.info.cwd ?? '')).toBe(path.resolve(siteA));
        await expect.poll(() => app.windowNames()).not.toContain('history');
      });
    });
});
