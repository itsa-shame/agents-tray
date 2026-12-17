import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { account } from '../../helpers/db';

const SIGN_IN_TIMEOUT_MS = 30_000;

test.describe('Subscriptions: a Codex subscription', () => {
  test.use({ agents: ['codex'] });

  test('SUB-30 · a Codex subscription starts its folder from the main one, signs in there, and its agents run on it',
    cases('SUB-30'), async ({ card, hub, sandbox, subscriptions }) => {
      // The main folder holds settings, instructions and a skill of the person's (Codex's own .system is not copied).
      const main = path.join(sandbox.home, '.codex');
      fs.writeFileSync(path.join(main, 'config.toml'), 'model = "gpt-5.5-codex"\n');
      fs.writeFileSync(path.join(main, 'AGENTS.md'), 'Answer briefly.\n');
      fs.mkdirSync(path.join(main, 'skills', 'test-skill'), { recursive: true });
      fs.writeFileSync(path.join(main, 'skills', 'test-skill', 'SKILL.md'), '# Test skill\n');
      fs.mkdirSync(path.join(main, 'skills', '.system'), { recursive: true });
      fs.writeFileSync(path.join(main, 'skills', '.system', 'core.md'), 'Codex\'s own\n');
      const mainAuth = fs.statSync(path.join(main, 'auth.json')).mtimeMs;
      const folder = path.join(sandbox.dataDir, 'codex', 'work');

      await test.step('the form offers what the main folder holds; the folder is seeded, then the subscription saved', async () => {
        await subscriptions.open();
        await subscriptions.chooseAgent('Codex');
        expect((await subscriptions.add.query())?.tooltip).toBe('Add Codex subscription');
        await subscriptions.add.click();
        await subscriptions.folderForm.open();
        // Skills are ticked at first (the items come once the window has read the main folder); settings and
        // instructions are ticked here by hand.
        await subscriptions.folderForm.seed('codex-skills').waitFor({ match: { isChecked: true } });
        for (const item of ['codex-config', 'codex-instructions']) {
          expect((await subscriptions.folderForm.seed(item).query())?.isChecked).toBe(false);
          await subscriptions.folderForm.seed(item).click();
          await subscriptions.folderForm.seed(item).waitFor({ match: { isChecked: true } });
        }
        // Items the main folder lacks are not offered.
        expect(await subscriptions.folderForm.seed('codex-prompts').query()).toBeNull();
        await subscriptions.folderForm.add('Work');

        await expect.poll(() => account(sandbox, 'work')?.agent, { timeout: 15_000 }).toBe('codex');
        for (const copied of ['config.toml', 'AGENTS.md', path.join('skills', 'test-skill', 'SKILL.md')]) {
          await expect.poll(() => fs.existsSync(path.join(folder, copied))).toBe(true);
        }
        expect(fs.existsSync(path.join(folder, 'skills', '.system'))).toBe(false);
      });

      await test.step('the sign-in: a terminal runs codex login on that folder; the main sign-in stays', async () => {
        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        expect(hub.terminalRequests()[0].arguments).toEqual(expect.arrayContaining(['--sign-in']));
        await expect.poll(() => fs.existsSync(path.join(folder, 'auth.json')), { timeout: SIGN_IN_TIMEOUT_MS }).toBe(true);
        expect(hub.net('auth.openai.com', '/oauth/token')).toHaveLength(1);
        expect(fs.statSync(path.join(main, 'auth.json')).mtimeMs).toBe(mainAuth);
      });

      await test.step('new agents on "Work" run Codex with CODEX_HOME on its folder', async () => {
        await card.open();
        await card.tile('work').waitFor({ state: 'visible', timeoutMs: 20_000 });
        await card.newAgentOn('work');
        const codex = await hub.waitForAgent('codex');
        expect(path.resolve(codex.info.codexHome ?? '')).toBe(folder);
        expect(path.resolve(codex.info.env?.CODEX_HOME ?? '')).toBe(folder);
        await codex.send({ type: 'exit' });
      });
    });
});
