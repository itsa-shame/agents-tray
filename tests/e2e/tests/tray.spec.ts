import type { TrayApp, TrayState } from '../lib/app';
import { Card } from '../lib/card';
import { expect, test } from '../lib/fixtures';
import { startByHand, workFolder } from '../lib/sessions';

const SESSION_TIMEOUT_MS = 20_000;

function trayState(app: TrayApp): () => Promise<Pick<TrayState, 'sessions' | 'badge'>> {
  return async () => {
    const { sessions, badge } = await app.tray.state();
    return { sessions, badge };
  };
}

test.describe('Tray icon', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('TRAY-03: the badge counts the sessions, one started by hand too, and goes when they end', async ({
    app, hub, sandbox,
  }) => {
    expect(await app.tray.state()).toMatchObject({ sessions: 0, badge: null, drawn: true });

    // Step 1: a Claude session from the card.
    const card = await Card.open(app);
    await card.tile('main').click();
    await card.newAgent.click();
    const claude = await hub.waitForAgent('claude');
    await expect.poll(trayState(app), { timeout: SESSION_TIMEOUT_MS }).toEqual({ sessions: 1, badge: '1' });

    // Step 2: Codex from the card, the Antigravity CLI by hand in a terminal of one's own.
    await card.tile('codex').click();
    await card.newAgent.click();
    const codex = await hub.waitForAgent('codex');
    const { handle: agy } = await startByHand(sandbox, hub, 'agy', workFolder(sandbox, 'site-a'));
    await expect.poll(trayState(app), { timeout: SESSION_TIMEOUT_MS }).toEqual({ sessions: 3, badge: '3' });
    expect((await app.tray.state()).drawn).toBe(true);

    // Step 3: all three end; the badge goes.
    await Promise.all([claude, codex, agy].map((agent) => agent.send({ type: 'exit' })));
    await expect.poll(trayState(app), { timeout: SESSION_TIMEOUT_MS }).toEqual({ sessions: 0, badge: null });
    expect((await app.tray.state()).drawn).toBe(true);
  });
});
