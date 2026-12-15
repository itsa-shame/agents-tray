import * as fs from 'node:fs';
import * as path from 'node:path';
import { setupToken } from '../../data/claude';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { account, settingsDatabase } from '../../helpers/db';
import { logLines, waitForLog } from '../../helpers/logs';
import { nativeClaude } from '../../helpers/platform';
import { CLIENT } from '../../services/clients';
import { keyRing } from '../../services/sandbox/sandbox';

/** A protected token: Windows' DPAPI blob in base64; elsewhere AES-GCM (`v1:` + base64) under the key ring's key. */
const DPAPI_BLOB = /^[A-Za-z0-9+/]+=*$/;
const AES_GCM_BLOB = /^v1:[A-Za-z0-9+/]+=*$/;
const KEY_RING_ENTRY = 'account=token-key;service=AgentsTray';

test.describe('Subscriptions: a Claude token subscription', () => {
  test.use({ agents: ['claude'] });

  test('SUB-26 · a token subscription is added from the card, its token protected and given to its agent only',
    cases('SUB-26', 'SUB-24', 'SUB-27'), async ({ addSubscription: wizard, card, hub, sandbox }) => {
      await card.open();

      await test.step('"+" → Claude: the window on this computer, where Claude is, then the folder\'s form; the token\'s by its link', async () => {
        await card.addSubscriptionFor('claude');
        await wizard.waitOpen();
        expect(await wizard.path()).toEqual(['Machine', 'Subscription']);
        await wizard.next.click();
        await wizard.waitForStep('Subscription');
        await wizard.folderName.waitFor({ state: 'visible' });
        await wizard.useToken.click();
        await wizard.name.waitFor({ state: 'visible' });
        await wizard.useFolder.waitFor({ state: 'visible' });
        expect((await wizard.tokenNote.query())?.visible ?? false).toBe(false);
      });

      await test.step('SUB-24: Get a token… opens a terminal running the tray\'s Claude with setup-token', async () => {
        await wizard.getToken.click();
        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        const [setup] = hub.terminalRequests();
        if (CLIENT.os === 'macos') {
          // Terminal keeps the window after setup-token ended: Claude runs on its own.
          expect(path.resolve(setup.program)).toBe(nativeClaude(sandbox));
          expect(setup.arguments).toEqual(['setup-token']);
        } else {
          // Windows Terminal and Linux terminals close with their command: the CLI runs it and waits for Enter.
          expect(path.resolve(setup.program)).toBe(path.resolve(CLIENT.cli(sandbox.dataDir)));
          expect(setup.arguments).toEqual(['setup-token', '--claude', nativeClaude(sandbox)]);
          await waitForLog(sandbox, 'cli', 'Agents tray: a token for a new Claude subscription');
        }
      });

      const token = setupToken();
      await test.step('SUB-26: named and pasted, the subscription is added at once, its token protected', async () => {
        await wizard.addToken('Work', token);
        await wizard.waitClosed();
        await card.open();
        await card.tile('work').waitFor({ state: 'visible', timeoutMs: 15_000 });
        const work = await card.tileModel('work');
        expect(work?.['Row.Name']).toBe('Work');
        expect(work?.['Row.PlanName']).toBe('token');

        const row = account(sandbox, 'work');
        expect(row).toMatchObject({ account_id: 'work', agent: 'claude', name: 'Work' });
        if (CLIENT.tokenProtection === 'dpapi') {
          expect(row?.protected_token).toMatch(DPAPI_BLOB);
        } else {
          // The key the app keeps in the Keychain / Secret Service (the sandbox's key ring, through the stand-ins).
          expect(row?.protected_token).toMatch(AES_GCM_BLOB);
          expect(keyRing(sandbox)[KEY_RING_ENTRY]).toMatch(/^[0-9A-F]{64}$/i);
        }
        expect(row?.protected_token).not.toContain('sk-ant-');
        expect(fs.readFileSync(settingsDatabase(sandbox)).includes(Buffer.from(token))).toBe(false);
        expect([...logLines(sandbox, 'app'), ...logLines(sandbox, 'backend'), ...logLines(sandbox, 'cli')]
          .some((line) => line.includes(token))).toBe(false);
        expect(logLines(sandbox, 'backend').some((line) => line.includes('accounts: added a subscription'))).toBe(true);
      });

      await test.step('SUB-27: New agent on "Work": the token reaches the agent\'s environment only', async () => {
        await card.newAgentOn('work');
        const claude = await hub.waitForAgent('claude');
        expect(claude.info.account).toBe('work');
        expect(claude.info.hasToken).toBe(true);
        expect(claude.info.env?.CLAUDE_CODE_OAUTH_TOKEN).toBe('<set>');
        expect(JSON.stringify(claude.info.args)).not.toContain('sk-ant-');
        expect(hub.terminalRequests()[1].arguments).toEqual(CLIENT.runArguments(sandbox.home, '--account', 'work'));
        await claude.send({ type: 'exit' });
      });
    });
});
