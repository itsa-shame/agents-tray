import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { account } from '../../helpers/db';
import { CLIENT } from '../../services/clients';

const SIGN_IN_TIMEOUT_MS = 30_000;
const TILE_TIMEOUT_MS = 20_000;

test.describe('Subscriptions: a Claude subscription in a folder of its own', () => {
  test.use({ agents: ['claude'] });

  test('SUB-43 · a Claude folder takes the ticked items of the master, signs in with claude auth login and runs on its CLAUDE_CONFIG_DIR',
    cases('SUB-43'), async ({ addSubscription: wizard, card, hub, sandbox }) => {
      // The master (the main folder) holds instructions, a rule, a skill of the person's and one synced from claude.ai.
      const main = path.join(sandbox.home, '.claude');
      fs.mkdirSync(path.join(main, 'rules'), { recursive: true });
      fs.writeFileSync(path.join(main, 'CLAUDE.md'), 'Answer briefly.\n');
      fs.writeFileSync(path.join(main, 'rules', 'sql.md'), 'Write SQL in lowercase.\n');
      fs.mkdirSync(path.join(main, 'skills', 'mine'), { recursive: true });
      fs.writeFileSync(path.join(main, 'skills', 'mine', 'SKILL.md'), '# Mine\n');
      fs.mkdirSync(path.join(main, 'skills', 'synced'), { recursive: true });
      fs.writeFileSync(path.join(main, 'skills', 'synced', 'SKILL.md'), '# From claude.ai\n');
      fs.writeFileSync(path.join(main, 'skills', 'synced', '.bucket-1_2'), '');
      const folder = path.join(sandbox.dataDir, 'claude', 'team');

      await test.step('"+" → Claude: the folder form copies from the master, skills and rules ticked', async () => {
        await card.open();
        await card.addSubscriptionFor('claude');
        await wizard.waitOpen();
        await wizard.next.click();
        await wizard.waitForStep('Subscription');
        await wizard.folderName.waitFor({ state: 'visible' });
        await wizard.useToken.waitFor({ state: 'visible' });
        // The master's items come after the form shows.
        await wizard.seed('claude-rules').waitFor({ state: 'visible' });
        for (const item of ['claude-rules', 'claude-skills']) {
          expect((await wizard.seed(item).query())?.isChecked).toBe(true);
        }
        expect((await wizard.seed('claude-instructions').query())?.isChecked).toBe(false);
        // What the master lacks is not offered.
        expect(await wizard.seed('claude-agents').query()).toBeNull();
        await wizard.addFolder('Team');
        await wizard.waitClosed();
      });

      await test.step('the folder gets the ticked items and the status line, never a synced skill', async () => {
        await expect.poll(() => account(sandbox, 'team')?.agent, { timeout: 15_000 }).toBe('claude');
        expect(account(sandbox, 'team')?.protected_token ?? null).toBeNull();
        await expect.poll(() => fs.existsSync(path.join(folder, 'rules', 'sql.md'))).toBe(true);
        expect(fs.existsSync(path.join(folder, 'skills', 'mine', 'SKILL.md'))).toBe(true);
        expect(fs.existsSync(path.join(folder, 'skills', 'synced'))).toBe(false);
        expect(fs.existsSync(path.join(folder, 'CLAUDE.md'))).toBe(false);
        expect(fs.readFileSync(path.join(folder, 'settings.json'), 'utf8')).toContain('statusline');
      });

      await test.step('the sign-in: a terminal runs claude auth login on that folder; the card shows its plan', async () => {
        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        expect(hub.terminalRequests()[0].arguments)
          .toEqual(CLIENT.runArguments(sandbox.home, '--account', 'team', '--sign-in'));
        await expect.poll(() => fs.existsSync(path.join(folder, '.claude.json')), { timeout: SIGN_IN_TIMEOUT_MS })
          .toBe(true);
        expect(JSON.parse(fs.readFileSync(path.join(folder, '.claude.json'), 'utf8')).oauthAccount?.planDisplayName)
          .toBe('Max');
        await card.open();
        await card.tile('team').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await expect.poll(async () => (await card.tileModel('team'))?.['Row.PlanName'], { timeout: TILE_TIMEOUT_MS })
          .toBe('Max');
      });

      await test.step('New agent on "Team": Claude runs with CLAUDE_CONFIG_DIR on its folder and no token', async () => {
        await card.newAgentOn('team');
        const claude = await hub.waitForAgent('claude');
        expect(claude.info.account).toBe('team');
        expect(claude.info.hasToken).toBe(false);
        expect(path.resolve(claude.info.env?.CLAUDE_CONFIG_DIR ?? '')).toBe(folder);
        await claude.send({ type: 'exit' });
      });
    });
});
