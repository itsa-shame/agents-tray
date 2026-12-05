import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { runCli } from '../lib/agents';
import { Card } from '../lib/card';
import { querySettings } from '../lib/db';
import { expect, test } from '../lib/fixtures';
import { logLines } from '../lib/logs';
import { isWindows } from '../lib/paths';
import { nativeClaude, runArguments } from '../lib/platform';
import { Settings } from '../lib/settings';
import { terminalRequests } from '../lib/versionsPage';

/** A token shaped like one from `claude setup-token` (the app checks the prefix and the length only). */
function setupToken(): string {
  return `sk-ant-oat01-${crypto.randomBytes(60).toString('base64url')}`;
}

/** Claude's status-line state with the subscription windows at these percentages, resetting in these seconds. */
function statusLine(fiveHour: number, fiveHourResetIn: number, weekly: number, weeklyResetIn: number): string {
  const now = Math.floor(Date.now() / 1000);
  return JSON.stringify({
    session_id: crypto.randomUUID(),
    cwd: 'C:\\Users\\user\\site',
    model: { id: 'claude-sonnet-4-5', display_name: 'Sonnet 4.5' },
    workspace: { current_dir: 'C:\\Users\\user\\site', project_dir: 'C:\\Users\\user\\site' },
    rate_limits: {
      five_hour: { used_percentage: fiveHour, resets_at: now + fiveHourResetIn },
      seven_day: { used_percentage: weekly, resets_at: now + weeklyResetIn },
    },
  });
}

test.describe('Subscriptions', () => {

  test.describe('three agents', () => {
    test.use({ agents: ['claude', 'codex', 'agy'] });

    test('SUB-01: a tile per subscription, in the agents\' order; SUB-14: a click selects a tile and names it on the launch line', async ({
      app,
    }) => {
      const card = await Card.open(app);
      await card.tile('antigravity').waitFor({ state: 'visible', timeoutMs: 20_000 });
      const tiles = await card.tiles();
      expect(tiles.map((tile) => tile['Row.Id'])).toEqual(['main', 'codex', 'antigravity']);
      expect(tiles.map((tile) => tile['Row.Name'])).toEqual(['Main', 'Main', 'Main']);
      // The default is Claude's main subscription, selected when the card opens.
      expect(tiles.map((tile) => tile['Row.IsDefault'])).toEqual([true, false, false]);
      expect(tiles.map((tile) => tile.IsSelected)).toEqual([true, false, false]);
      expect((await card.addSubscription.query())?.tooltip).toBe('Add subscription');
      expect((await card.viewMenu.query())?.tooltip).toBe('View');
      expect(tiles[0]['Row.Tooltip']).toMatch(/^Main/);

      // SUB-14: the selection moves, the launch line follows, the card keeps its height.
      const height = (await app.windows()).find((window) => window.name === 'card')?.height;
      for (const [id, launch] of [['codex', 'Codex · Main'], ['antigravity', 'Antigravity · Main'], ['main', 'Claude · Main']]) {
        await card.tile(id).click();
        await card.tile(id).waitFor({ match: { 'model.IsSelected': true } });
        await card.launchName.waitFor({ text: launch });
        expect((await card.tiles()).filter((tile) => tile.IsSelected).map((tile) => tile['Row.Id'])).toEqual([id]);
      }
      expect((await app.windows()).find((window) => window.name === 'card')?.height).toBe(height);
    });

    test('SUB-09: the limit rings, the details and the tooltip show the windows the status line reported', async ({
      app, sandbox,
    }) => {
      const card = await Card.open(app);
      await card.tile('main').waitFor({ state: 'visible', timeoutMs: 20_000 });

      // Claude pipes its state to the status line, which the app's CLI records for the subscription.
      const fed = await runCli(sandbox, ['statusline'], statusLine(41, 3 * 3600 + 20 * 60 + 30, 22, 4 * 86_400 + 3600));
      expect(fed.status).toBe(0);
      await card.tile('main').waitFor({ match: { 'model.RingsText': '41% · 22%' }, timeoutMs: 20_000 });
      expect((await card.tileModel('main'))?.['Row.Tooltip']).toContain('5-hour 41% · Weekly 22%');
      await card.tile('main').click();
      const details = await card.details('main').waitFor({ contains: 'resets in 3h 20m' });
      expect(details?.texts).toEqual(expect.arrayContaining(['5-hour', '41%', 'resets in 3h 20m', 'Weekly', '22%',
        'resets in 4d']));

      // A window whose reset has passed reads "reset", and the tooltip follows.
      await runCli(sandbox, ['statusline'], statusLine(41, -60, 22, 4 * 86_400));
      await card.tile('main').waitFor({ match: { 'model.RingsText': '0% · 22%' }, timeoutMs: 20_000 });
      expect((await card.tileModel('main'))?.['Row.Tooltip']).toContain('5-hour 0%');
      await card.details('main').waitFor({ contains: 'reset' });
    });
  });

  test.describe('Claude installed', () => {
    test.use({ agents: ['claude'] });

    test('SUB-24: Get a token… runs claude setup-token; SUB-26: a token subscription is added, its token protected; SUB-27: only its agent\'s environment holds the token', async ({
      app, hub, sandbox,
    }) => {
      const card = await Card.open(app);
      await card.addSubscription.click();
      // SUB-28 (A3): "+" lists the installed agents only.
      await card.menuItem('claude').waitFor({ state: 'visible' });
      expect(await card.menuItem('codex').query()).toBeNull();
      expect(await card.menuItem('antigravity').query()).toBeNull();
      await card.menuItem('claude').click();
      await card.addName.waitFor({ state: 'visible' });

      // SUB-24: a terminal running the tray's Claude with setup-token.
      await card.addGetToken.click();
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      const [setup] = terminalRequests(hub);
      expect(path.resolve(setup.program)).toBe(nativeClaude(sandbox));
      expect(setup.arguments).toEqual(['setup-token']);

      // SUB-26: named and pasted, the subscription is added at once.
      const token = setupToken();
      await card.addName.fill('Work');
      await card.addToken.fill(token);
      await card.addConfirm.click();
      await card.tile('work').waitFor({ state: 'visible', timeoutMs: 15_000 });
      const work = await card.tileModel('work');
      expect(work?.['Row.Name']).toBe('Work');
      expect(work?.['Row.PlanName']).toBe('token');

      const [row] = querySettings<{ account_id: string; agent: string; name: string; protected_token: string }>(sandbox,
        'select a.account_id, a.agent, a.name, a.protected_token from accounts a where a.account_id = ?', 'work');
      expect(row).toMatchObject({ account_id: 'work', agent: 'claude', name: 'Work' });
      // Windows: a base64 DPAPI blob. macOS and Linux: AES-GCM (`v1:` + base64) under a key the app keeps in the
      // Keychain / Secret Service (the sandbox's key ring, written through the security / secret-tool stand-ins).
      if (isWindows) {
        expect(row.protected_token).toMatch(/^[A-Za-z0-9+/]+=*$/);
      } else {
        expect(row.protected_token).toMatch(/^v1:[A-Za-z0-9+/]+=*$/);
        const ring = JSON.parse(fs.readFileSync(path.join(sandbox.root, 'keyring.json'), 'utf8')) as Record<string, string>;
        expect(ring['account=token-key;service=AgentsTray']).toMatch(/^[0-9A-F]{64}$/i);
      }
      expect(row.protected_token).not.toContain('sk-ant-');
      expect(fs.readFileSync(path.join(sandbox.dataDir, 'agents-tray.db')).includes(Buffer.from(token))).toBe(false);
      expect([...logLines(sandbox, 'app'), ...logLines(sandbox, 'cli')].some((line) => line.includes(token))).toBe(false);
      expect(logLines(sandbox, 'app').some((line) => line.includes('accounts: added a subscription'))).toBe(true);

      // SUB-27: New agent on "Work": the token reaches the agent's environment only, never its command line.
      await card.tile('work').click();
      await card.newAgent.click();
      const claude = await hub.waitForAgent('claude');
      expect(claude.info.account).toBe('work');
      expect(claude.info.hasToken).toBe(true);
      expect(claude.info.env?.CLAUDE_CODE_OAUTH_TOKEN).toBe('<set>');
      expect(JSON.stringify(claude.info.args)).not.toContain('sk-ant-');
      const launch = terminalRequests(hub)[1];
      expect(launch.arguments).toEqual(runArguments(sandbox.home, '--account', 'work'));
      await claude.send({ type: 'exit' });
    });
  });

  test.describe('Codex installed by its own installer', () => {
    test.use({ agents: ['codex'] });

    test('SUB-30: a Codex subscription starts its folder from the main one, signs in there, and its agents run on it', async ({
      app, hub, sandbox,
    }) => {
      // The main folder holds settings, instructions and a skill of the person's (Codex's own .system is not copied).
      const main = path.join(sandbox.home, '.codex');
      fs.writeFileSync(path.join(main, 'config.toml'), 'model = "gpt-5.5-codex"\n');
      fs.writeFileSync(path.join(main, 'AGENTS.md'), 'Answer briefly.\n');
      fs.mkdirSync(path.join(main, 'skills', 'test-skill'), { recursive: true });
      fs.writeFileSync(path.join(main, 'skills', 'test-skill', 'SKILL.md'), '# Test skill\n');
      fs.mkdirSync(path.join(main, 'skills', '.system'), { recursive: true });
      fs.writeFileSync(path.join(main, 'skills', '.system', 'core.md'), 'Codex\'s own\n');
      const mainAuth = fs.statSync(path.join(main, 'auth.json')).mtimeMs;

      const settings = await Settings.open(app, 'Subscriptions');
      await settings.byId('subscriptions-agent').select('Codex');
      expect((await settings.byId('subscriptions-add').query())?.tooltip).toBe('Add Codex subscription');
      await settings.byId('subscriptions-add').click();
      await settings.byId('folder-form-name').waitFor({ state: 'visible' });
      for (const item of ['codex-config', 'codex-instructions', 'codex-skills']) {
        expect((await settings.byId(`seed:${item}`).query())?.isChecked).toBe(true);
      }
      // Items the main folder lacks are not offered.
      expect(await settings.byId('seed:codex-prompts').query()).toBeNull();
      await settings.byId('folder-form-name').fill('Work');
      await settings.byId('folder-form-confirm').click();

      // The folder is seeded first, then the subscription saved.
      const folder = path.join(sandbox.dataDir, 'codex', 'work');
      await expect.poll(() => querySettings<{ agent: string }>(sandbox,
        'select a.agent from accounts a where a.account_id = ?', 'work'), { timeout: 15_000 }).toEqual([{ agent: 'codex' }]);
      for (const copied of ['config.toml', 'AGENTS.md', path.join('skills', 'test-skill', 'SKILL.md')]) {
        await expect.poll(() => fs.existsSync(path.join(folder, copied))).toBe(true);
      }
      expect(fs.existsSync(path.join(folder, 'skills', '.system'))).toBe(false);

      // The sign-in: a terminal runs codex login on that folder; the main sign-in stays as it was.
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      expect(terminalRequests(hub)[0].arguments).toEqual(expect.arrayContaining(['--sign-in']));
      await expect.poll(() => fs.existsSync(path.join(folder, 'auth.json')), { timeout: 30_000 }).toBe(true);
      expect(hub.net('auth.openai.com', '/oauth/token')).toHaveLength(1);
      expect(fs.statSync(path.join(main, 'auth.json')).mtimeMs).toBe(mainAuth);

      // New agents on "Work" run Codex with CODEX_HOME on its folder.
      const card = await Card.open(app);
      await card.tile('work').waitFor({ state: 'visible', timeoutMs: 20_000 });
      await card.tile('work').click();
      await card.newAgent.click();
      const codex = await hub.waitForAgent('codex');
      expect(path.resolve(codex.info.codexHome ?? '')).toBe(folder);
      expect(path.resolve(codex.info.env?.CODEX_HOME ?? '')).toBe(folder);
      await codex.send({ type: 'exit' });
    });
  });

  test.describe('Codex and Antigravity installed, not signed in', () => {
    test.use({ agents: ['claude', 'codex', 'agy'], signedOut: ['codex', 'agy'] });

    test('SUB-28: "+" signs the main Codex and Antigravity subscriptions in, without touching the last folder', async ({
      app, hub, sandbox,
    }) => {
      const lastFolder = () => querySettings<{ last_folder: string | null }>(sandbox,
        'select gs.last_folder from general_settings gs')[0]?.last_folder ?? null;
      const before = lastFolder();
      const card = await Card.open(app);
      await card.tile('main').waitFor({ state: 'visible', timeoutMs: 20_000 });

      // Codex: the terminal runs the tray's CLI, which runs codex login on the main folder.
      await card.addSubscription.click();
      await card.menuItem('codex').click();
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      const [codexSignIn] = terminalRequests(hub);
      expect(codexSignIn.arguments).toEqual(expect.arrayContaining(['run', '--agent', 'codex', '--sign-in']));
      expect(path.resolve(codexSignIn.folder)).toBe(path.resolve(sandbox.home));
      const auth = path.join(sandbox.home, '.codex', 'auth.json');
      await expect.poll(() => fs.existsSync(auth), { timeout: 30_000 }).toBe(true);
      expect(hub.net('auth.openai.com', '/oauth/token')).toHaveLength(1);
      await card.tile('codex').waitFor({ state: 'visible', timeoutMs: 20_000 });

      // Antigravity has no sign-in command: the terminal runs agy, which asks to sign in on start.
      await card.addSubscription.click();
      await card.menuItem('antigravity').click();
      await expect.poll(() => terminalRequests(hub).length).toBe(2);
      expect(terminalRequests(hub)[1].arguments).toEqual(expect.arrayContaining(['run', '--agent', 'antigravity', '--sign-in']));
      const agy = await hub.waitForAgent('agy');
      expect(agy.info.signedIn).toBe(true);
      expect(agy.info.args?.some((arg) => arg.startsWith('--gemini_dir'))).toBe(false);
      expect(hub.net('oauth2.googleapis.com', '/token')).toHaveLength(1);
      expect(fs.existsSync(path.join(sandbox.home, '.gemini', 'antigravity-cli', 'antigravity-oauth-token'))).toBe(true);
      await agy.send({ type: 'exit' });
      await card.tile('antigravity').waitFor({ state: 'visible', timeoutMs: 20_000 });

      // Sign-ins do not count as work in a folder.
      expect(lastFolder()).toBe(before);
    });
  });

  test.describe('three agents signed in', () => {
    test.use({ agents: ['claude', 'codex', 'agy'] });

    test('SUB-32: an Antigravity subscription gets its own folder, the status line and its own login', async ({
      app, hub, sandbox,
    }) => {
      // agy leaves mcp_config.json empty; the form offers items with content only.
      const main = path.join(sandbox.home, '.gemini');
      fs.mkdirSync(path.join(main, 'config'), { recursive: true });
      fs.writeFileSync(path.join(main, 'config', 'mcp_config.json'), '{"mcpServers": {}}');
      const mainToken = fs.readFileSync(path.join(main, 'antigravity-cli', 'antigravity-oauth-token'), 'utf8');

      // SUB-29: once signed in, "+" opens the settings' form for the agent.
      const card = await Card.open(app);
      await card.tile('antigravity').waitFor({ state: 'visible', timeoutMs: 20_000 });
      await card.addSubscription.click();
      await card.menuItem('antigravity').click();
      const settings = Settings.attach(await app.waitForWindow('settings'));
      await settings.byId('folder-form-name').waitFor({ state: 'visible' });
      expect((await settings.byId('folder-form-warning').query())?.text).toMatch(/^Risk to your Google account/);
      expect((await settings.byId('seed:agy-settings').query())?.text).toMatch(
        /^Settings \(settings\.json\): trusted folders, model; the status line is set either way/);
      expect((await settings.byId('seed:agy-mcp').query())?.text).toMatch(/^MCP servers \(mcp_config\.json\)/);

      await settings.byId('seed:agy-settings').click();
      await settings.byId('seed:agy-settings').waitFor({ match: { isChecked: false } });
      await settings.byId('folder-form-name').fill('Second');
      await settings.byId('folder-form-confirm').click();

      // The folder: the status line set anyway, the MCP servers copied.
      const folder = path.join(sandbox.dataDir, 'agy', 'second');
      const cliSettings = path.join(folder, 'antigravity-cli', 'settings.json');
      await expect.poll(() => fs.existsSync(cliSettings), { timeout: 15_000 }).toBe(true);
      const statusLine = JSON.parse(fs.readFileSync(cliSettings, 'utf8')).statusLine as { command?: string };
      expect(statusLine.command).toMatch(/agents-tray-cli(\.exe)?["']? statusline --agent antigravity/);
      expect(fs.readFileSync(path.join(folder, 'config', 'mcp_config.json'), 'utf8')).toBe('{"mcpServers": {}}');

      // The sign-in: agy on that folder, its login kept in a file there; the main login untouched.
      const agy = await hub.waitForAgent('agy');
      expect(agy.info.args).toEqual(expect.arrayContaining([`--gemini_dir=${folder}`]));
      expect(agy.info.env?.SSH_CONNECTION).toBe('127.0.0.1 0 127.0.0.1 22');
      expect(path.resolve(agy.info.geminiDir ?? '')).toBe(folder);
      expect(fs.existsSync(path.join(folder, 'antigravity-cli', 'antigravity-oauth-token'))).toBe(true);
      expect(fs.readFileSync(path.join(main, 'antigravity-cli', 'antigravity-oauth-token'), 'utf8')).toBe(mainToken);
      await agy.send({ type: 'exit' });

      // The main tile's agent still runs on the main folder, signed in as before.
      await card.tile('antigravity').click();
      await card.newAgent.click();
      const mainAgy = await hub.nthAgent('agy', 1);
      expect(path.resolve(mainAgy.info.geminiDir ?? '')).toBe(main);
      expect(mainAgy.info.signedIn).toBe(true);
      expect(hub.net('oauth2.googleapis.com', '/token')).toHaveLength(1);
      await mainAgy.send({ type: 'exit' });
    });
  });

  test.describe('Claude and Codex installed', () => {
    test.use({ agents: ['claude', 'codex'] });

    test('SUB-33: the subscriptions page lists the agent\'s subscriptions with their default, plan and actions', async ({
      app,
    }) => {
      const settings = await Settings.open(app, 'Subscriptions');
      const agent = await settings.byId('subscriptions-agent').waitFor({ state: 'visible' });
      expect((agent?.options as Array<{ value: string }>).map((option) => option.value)).toEqual(['Claude', 'Codex']);
      await settings.byId('subscriptions-agent').select('Claude');

      // A second Claude subscription through the form under the table (SUB-36).
      expect((await settings.byId('subscriptions-add').query())?.tooltip).toBe('Add Claude subscription');
      await settings.byId('subscriptions-add').click();
      await settings.byId('claude-form-name').fill('Work');
      await settings.byId('claude-form-token').fill(setupToken());
      await settings.byId('claude-form-confirm').click();
      await settings.byId('subscription:work').waitFor({ state: 'visible', timeoutMs: 15_000 });

      const rows = await settings.rows<{ Name: string; Plan: string; IsDefault: boolean }>('subscriptions-rows',
        'subscription');
      expect(rows.map((row) => row.id)).toEqual(['subscription:main', 'subscription:work']);
      expect(rows.map((row) => row.IsDefault)).toEqual([true, false]);
      expect(rows[1]).toMatchObject({ Name: 'Work', Plan: 'token' });
      expect((await settings.byId('subscriptions-help').query())?.text).toBe(
        'The marked one is the default: the tray menu, Resume and the tile selected when the card opens use it.');

      // The main one cannot be removed; the token one can.
      await settings.byId('subscription:main').byId('name').click();
      expect((await settings.byId('subscriptions-remove').query())).toMatchObject({ enabled: false, tooltip: 'Remove' });
      await settings.byId('subscription:work').byId('name').click();
      await settings.byId('subscriptions-remove').waitFor({ state: 'enabled' });
      expect((await settings.byId('subscriptions-rename').query())?.tooltip).toBe('Rename');

      await settings.byId('subscriptions-agent').select('Codex');
      await settings.byId('subscription:codex').waitFor({ state: 'visible' });
    });
  });
});
