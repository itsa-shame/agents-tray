import * as path from 'node:path';
import { Card } from '../lib/card';
import { expect, test } from '../lib/fixtures';
import { finishedClaudeSession, workFolder } from '../lib/sessions';

test.describe('Session history', () => {
  test.use({ agents: ['claude'] });

  test('HIS-01: History opens the search window: tabs per folder, rows without a resume button; HIS-05: a click on a row resumes it, the pin does not', async ({
    app, hub, sandbox,
  }) => {
    const siteA = workFolder(sandbox, 'site-a');
    const siteB = workFolder(sandbox, 'site-b');
    const first = await finishedClaudeSession(sandbox, hub, siteA, 'Site A layout');
    const second = await finishedClaudeSession(sandbox, hub, siteB, 'Site B checkout');

    const card = await Card.open(app);
    await card.window.byId(`recent:${second}`).waitFor({ state: 'visible', timeoutMs: 20_000 });
    await card.window.byId('card-history').click();

    // HIS-01: a window of its own, about 720 × 600, titled "Search sessions"; the card hides.
    const history = await app.waitForWindow('history');
    const info = (await app.windows()).find((window) => window.name === 'history');
    expect(info?.title).toBe('Search sessions');
    expect(info?.width).toBeGreaterThanOrEqual(700);
    expect(info?.height).toBeGreaterThanOrEqual(580);
    await expect.poll(() => app.client.journal.filter((entry) => entry.action === 'card-hidden').length)
      .toBeGreaterThan(0);

    // The tabs: All, then a tab per project folder; the rows of both sessions, none with a resume button.
    await history.byId(`recent:${first}`).waitFor({ state: 'visible', timeoutMs: 15_000 });
    await history.byId(`recent:${second}`).waitFor({ state: 'visible' });
    expect((await history.byId('history-loading').query())?.visible ?? false).toBe(false);
    const tabs = (await history.byId('history-tab:*').queryAll()).filter((tab) => tab.visible)
      .sort((a, b) => (a.bounds?.x ?? 0) - (b.bounds?.x ?? 0))
      .map((tab) => tab.id);
    expect(tabs[0]).toBe('history-tab:all');
    expect(tabs.slice(1).sort()).toEqual([`history-tab:${siteA}`, `history-tab:${siteB}`].sort());
    expect((await history.byId(`recent:${first}`).byId('resume').query())?.visible ?? false).toBe(false);

    // HIS-05: the pin pins the row and resumes nothing.
    const row = history.byId(`recent:${first}`);
    await row.hover();
    await row.byId('pin').click();
    await row.waitFor({ match: { 'model.Row.IsPinned': true } });
    expect(hub.agents.filter((agent) => agent.info.kind === 'claude')).toHaveLength(2);

    // A click on the row resumes the session in its folder, and the history closes.
    await history.byId(`recent:${first}`).byId('open').click();
    const resumed = await hub.nthAgent('claude', 2);
    expect(resumed.info.args).toEqual(['--resume', first]);
    expect(path.resolve(resumed.info.cwd ?? '')).toBe(path.resolve(siteA));
    await expect.poll(async () => (await app.windows()).map((window) => window.name)).not.toContain('history');
  });
});
