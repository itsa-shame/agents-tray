import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import type { TrayClient } from '../../services/clients';
import type { TrayState } from '../../services/engine/protocol';
import { startByHand } from '../../services/agents/sessions';
import { workFolder } from '../../services/sandbox/sandbox';

const SESSION_TIMEOUT_MS = 20_000;

/** The sessions the icon counts and its badge, for `expect.poll`. */
function badgeOf(app: TrayClient): () => Promise<Pick<TrayState, 'sessions' | 'badge'>> {
  return async () => {
    const { sessions, badge } = await app.tray.state();
    return { sessions, badge };
  };
}

test.describe('Tray icon', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('TRAY-03 · the badge counts the sessions, one started by hand too, and goes when they end', cases('TRAY-03'), async ({
    app, card, hub, sandbox,
  }) => {
    expect(await app.tray.state()).toMatchObject({ sessions: 0, badge: null, drawn: true });

    const claude = await test.step('Step 1: a Claude session from the card', async () => {
      await card.open();
      await card.newAgentOn('main');
      const agent = await hub.waitForAgent('claude');
      await expect.poll(badgeOf(app), { timeout: SESSION_TIMEOUT_MS }).toEqual({ sessions: 1, badge: '1' });
      return agent;
    });

    const [codex, agy] = await test.step('Step 2: Codex from the card, the Antigravity CLI by hand', async () => {
      await card.newAgentOn('codex');
      const codexAgent = await hub.waitForAgent('codex');
      const { handle } = await startByHand(sandbox, hub, 'agy', workFolder(sandbox, 'site-a'));
      await expect.poll(badgeOf(app), { timeout: SESSION_TIMEOUT_MS }).toEqual({ sessions: 3, badge: '3' });
      expect((await app.tray.state()).drawn).toBe(true);
      return [codexAgent, handle] as const;
    });

    await test.step('Step 3: all three end; the badge goes', async () => {
      await Promise.all([claude, codex, agy].map((agent) => agent.send({ type: 'exit' })));
      await expect.poll(badgeOf(app), { timeout: SESSION_TIMEOUT_MS }).toEqual({ sessions: 0, badge: null });
      expect((await app.tray.state()).drawn).toBe(true);
    });
  });
});
