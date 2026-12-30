import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { startByHand } from '../../services/agents/sessions';
import type { TrayClient } from '../../services/clients';
import type { TrayState } from '../../services/engine/protocol';
import { workFolder } from '../../services/sandbox/sandbox';

const STATE_TIMEOUT_MS = 20_000;

type Look = Pick<TrayState, 'working' | 'waiting' | 'finished' | 'face' | 'lamp'>;

/** What the icon tells about the agents, for `expect.poll`. */
function lookOf(app: TrayClient): () => Promise<Look> {
  return async () => {
    const { working, waiting, finished, face, lamp } = await app.tray.state();
    return { working, waiting, finished, face, lamp };
  };
}

const IDLE: Look = { working: 0, waiting: 0, finished: 0, face: 'neutral', lamp: null };

test.describe('Tray icon: the face and the lamp', () => {
  test.use({ agents: ['claude'] });

  test('TRAY-24 · an agent that asks makes a surprised face under a yellow lamp, a working one rolls the eyes',
    cases('TRAY-24', 'TRAY-04'), async ({ app, hub, sandbox, card }) => {
      expect(await app.tray.state()).toMatchObject({ sessions: 0, face: 'mark', lamp: null });
      const { handle: first } = await startByHand(sandbox, hub, 'claude', workFolder(sandbox, 'site-a'));
      const { handle: second } = await startByHand(sandbox, hub, 'claude', workFolder(sandbox, 'site-b'));

      await test.step('both idle: a neutral face, no lamp', async () => {
        await expect.poll(async () => (await app.tray.state()).sessions, { timeout: STATE_TIMEOUT_MS }).toBe(2);
        expect(await lookOf(app)()).toEqual(IDLE);
      });

      await test.step('one works: the eyes roll', async () => {
        await first.send({ type: 'status', value: 'busy' });
        await expect.poll(lookOf(app), { timeout: STATE_TIMEOUT_MS }).toEqual({ ...IDLE, working: 1, face: 'rolling' });
        expect((await app.tray.state()).drawn).toBe(true);
      });

      await test.step('the other asks: surprised, the yellow lamp, the tooltip and the row say so', async () => {
        await second.send({ type: 'status', value: 'waiting' });
        await expect.poll(lookOf(app), { timeout: STATE_TIMEOUT_MS })
          .toEqual({ ...IDLE, working: 1, waiting: 1, face: 'surprised', lamp: 'yellow' });
        const state = await app.tray.state();
        expect(state.tooltip).toMatch(/2 sessions · 1 working · 1 waiting for you$/);
        expect(state.drawn).toBe(true);
        await card.open();
        const rows = await card.window.byId('session:*').queryAll();
        expect(rows.map((row) => row.model?.['Row.Waiting']).sort()).toEqual([false, true]);
      });

      await test.step('answered, both idle again', async () => {
        await first.send({ type: 'status', value: 'idle' });
        await second.send({ type: 'status', value: 'idle' });
        await expect.poll(lookOf(app), { timeout: STATE_TIMEOUT_MS }).toEqual(IDLE);
      });
    });

  test('TRAY-25 · a finished turn lights the green lamp until the card is opened or the next turn starts',
    cases('TRAY-25'), async ({ app, hub, sandbox, card }) => {
      const { handle } = await startByHand(sandbox, hub, 'claude', workFolder(sandbox, 'site-a'));
      const finished: Look = { ...IDLE, finished: 1, lamp: 'green' };
      const turn = async (): Promise<void> => {
        await handle.send({ type: 'status', value: 'busy' });
        await expect.poll(async () => (await app.tray.state()).working, { timeout: STATE_TIMEOUT_MS }).toBe(1);
        await handle.send({ type: 'status', value: 'shell' });
      };

      await test.step('the turn ends, a command left in the background: the green lamp', async () => {
        await turn();
        await expect.poll(lookOf(app), { timeout: STATE_TIMEOUT_MS }).toEqual(finished);
        expect((await app.tray.state()).tooltip).toMatch(/1 session · 1 finished$/);
      });

      await test.step('the next turn takes it off, its end lights it again', async () => {
        await turn();
        await expect.poll(lookOf(app), { timeout: STATE_TIMEOUT_MS }).toEqual(finished);
      });

      await test.step('the card opened: seen', async () => {
        await card.open();
        await expect.poll(lookOf(app), { timeout: STATE_TIMEOUT_MS }).toEqual(IDLE);
      });
    });
});
