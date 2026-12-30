import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { readJson } from '../../helpers/files';
import { agyTokenFile } from '../../services/agents/installer';

const EMPTY_MCP = '{"mcpServers": {}}';

test.describe('Subscriptions: an Antigravity subscription', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('SUB-32 · an Antigravity subscription gets its own folder, the status line and its own login',
    cases('SUB-32', 'SUB-29'), async ({ addSubscription: wizard, card, hub, sandbox }) => {
      // agy leaves mcp_config.json empty; the form offers items with content only.
      const main = path.join(sandbox.home, '.gemini');
      fs.mkdirSync(path.join(main, 'config'), { recursive: true });
      fs.writeFileSync(path.join(main, 'config', 'mcp_config.json'), EMPTY_MCP);
      const mainToken = fs.readFileSync(agyTokenFile(sandbox), 'utf8');
      const folder = path.join(sandbox.dataDir, 'agy', 'second');

      await test.step('SUB-29: once signed in, "+" opens the window\'s form for another subscription', async () => {
        await card.open();
        await card.tile('antigravity').waitFor({ state: 'visible', timeoutMs: 20_000 });
        await card.addSubscriptionFor('antigravity');
        await wizard.waitOpen();
        await wizard.next.click();
        await wizard.folderName.waitFor({ state: 'visible' });
        expect((await wizard.folderWarning.query())?.text).toMatch(/^Risk to your Google account/);
        await wizard.seed('agy-settings').waitFor({ state: 'visible' });
        expect((await wizard.seed('agy-settings').query())?.text).toMatch(
          /^Settings \(settings\.json\): trusted folders, model; the status line is set either way/);
        expect((await wizard.seed('agy-mcp').query())?.text).toMatch(/^MCP servers \(mcp_config\.json\)/);
      });

      await test.step('the folder: the status line set anyway, the MCP servers copied', async () => {
        await wizard.seed('agy-settings').click();
        await wizard.seed('agy-settings').waitFor({ match: { isChecked: false } });
        await wizard.addFolder('Second');
        await wizard.skipBrowserProfile();
        await wizard.waitClosed();

        const cliSettings = path.join(folder, 'antigravity-cli', 'settings.json');
        await expect.poll(() => fs.existsSync(cliSettings), { timeout: 15_000 }).toBe(true);
        const statusLine = readJson<{ statusLine: { command?: string } }>(cliSettings).statusLine;
        expect(statusLine?.command).toMatch(/agents-toolkit-cli(\.exe)?["']? statusline --agent antigravity/);
        expect(fs.readFileSync(path.join(folder, 'config', 'mcp_config.json'), 'utf8')).toBe(EMPTY_MCP);
      });

      await test.step('the sign-in: agy on that folder, its login kept in a file there; the main login untouched', async () => {
        const agy = await hub.waitForAgent('agy');
        expect(agy.info.args).toEqual(expect.arrayContaining([`--gemini_dir=${folder}`]));
        expect(agy.info.env?.SSH_CONNECTION).toBe('127.0.0.1 0 127.0.0.1 22');
        expect(path.resolve(agy.info.geminiDir ?? '')).toBe(folder);
        expect(fs.existsSync(path.join(folder, 'antigravity-cli', 'antigravity-oauth-token'))).toBe(true);
        expect(fs.readFileSync(agyTokenFile(sandbox), 'utf8')).toBe(mainToken);
        await agy.send({ type: 'exit' });
      });

      await test.step('the main tile\'s agent still runs on the main folder, signed in as before', async () => {
        await card.open();
        await card.newAgentOn('antigravity');
        const mainAgy = await hub.nthAgent('agy', 1);
        expect(path.resolve(mainAgy.info.geminiDir ?? '')).toBe(main);
        expect(mainAgy.info.signedIn).toBe(true);
        expect(hub.net('oauth2.googleapis.com', '/token')).toHaveLength(1);
        await mainAgy.send({ type: 'exit' });
      });
    });
});
