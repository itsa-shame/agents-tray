import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { lastFolder } from '../../helpers/db';
import { agyTokenFile } from '../../services/agents/installer';

const SIGN_IN_TIMEOUT_MS = 30_000;
const TILE_TIMEOUT_MS = 20_000;

test.describe('Subscriptions: signing the main subscriptions in', () => {
  test.use({ agents: ['claude', 'codex', 'agy'], signedOut: ['codex', 'agy'] });

  test('SUB-28 · "+" signs the main Codex and Antigravity subscriptions in, the first under a typed name, without touching the last folder',
    cases('SUB-28'), async ({ addSubscription: wizard, card, hub, sandbox }) => {
      const before = lastFolder(sandbox);
      await card.open();
      await card.tile('main').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });

      await test.step('Codex: the terminal runs the tray\'s CLI, which runs codex login on the main folder', async () => {
        await card.addSubscriptionFor('codex');
        await wizard.waitOpen();
        await wizard.next.click();
        await wizard.signInIntro.waitFor({ state: 'visible', contains: 'Codex is not signed in on this computer yet' });
        // The name typed here is the main subscription's from now on; Antigravity's below keeps "Main".
        await wizard.signInName.fill('Work');
        await wizard.signIn.click();
        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        const [codexSignIn] = hub.terminalRequests();
        expect(codexSignIn.arguments).toEqual(expect.arrayContaining(['run', '--agent', 'codex', '--sign-in']));
        expect(path.resolve(codexSignIn.folder)).toBe(path.resolve(sandbox.home));
        const auth = path.join(sandbox.home, '.codex', 'auth.json');
        await expect.poll(() => fs.existsSync(auth), { timeout: SIGN_IN_TIMEOUT_MS }).toBe(true);
        expect(hub.net('auth.openai.com', '/oauth/token')).toHaveLength(1);
        await wizard.signedIn.waitFor({
          state: 'visible', text: 'Codex is signed in on this computer.', timeoutMs: TILE_TIMEOUT_MS,
        });
        await wizard.close.waitFor({ text: 'Close' });
        await wizard.close.click();
        await wizard.waitClosed();
        await card.open();
        await card.tile('codex').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await card.tile('codex').waitFor({ match: { 'model.Row.Name': 'Work' }, timeoutMs: TILE_TIMEOUT_MS });
      });

      await test.step('Antigravity has no sign-in command: the terminal runs agy, which signs in on start', async () => {
        await card.addSubscriptionFor('antigravity');
        await wizard.waitOpen();
        await wizard.next.click();
        await wizard.signIn.click();
        await expect.poll(() => hub.terminalRequests().length).toBe(2);
        expect(hub.terminalRequests()[1].arguments)
          .toEqual(expect.arrayContaining(['run', '--agent', 'antigravity', '--sign-in']));
        const agy = await hub.waitForAgent('agy');
        expect(agy.info.signedIn).toBe(true);
        expect(agy.info.args?.some((arg) => arg.startsWith('--gemini_dir'))).toBe(false);
        expect(hub.net('oauth2.googleapis.com', '/token')).toHaveLength(1);
        expect(fs.existsSync(agyTokenFile(sandbox))).toBe(true);
        await agy.send({ type: 'exit' });
        await wizard.signedIn.waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await wizard.close.click();
        await wizard.waitClosed();
        await card.open();
        await card.tile('antigravity').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await card.tile('antigravity').waitFor({ match: { 'model.Row.Name': 'Main' }, timeoutMs: TILE_TIMEOUT_MS });
      });

      // Sign-ins do not count as work in a folder.
      expect(lastFolder(sandbox)).toBe(before);
    });
});
