import * as path from 'node:path';
import { Card } from '../lib/card';
import { querySettings } from '../lib/db';
import { expect, test } from '../lib/fixtures';
import { isMac, isWindows } from '../lib/paths';
import { runArguments } from '../lib/platform';
import { Settings } from '../lib/settings';
import { terminalRequests } from '../lib/versionsPage';

/** A row of the configurations table (LaunchConfigRow). */
interface ConfigRow {
  readonly Id: string | null;
  readonly Key: string;
  readonly Name: string;
  readonly Arguments: string;
  readonly IsDefault: boolean;
  readonly IsSelected: boolean;
}

const PRESETS: Record<string, Array<[string, string]>> = {
  Claude: [
    ['Plan', '--permission-mode plan'], ['Accept edits', '--permission-mode acceptEdits'], ['Auto', '--permission-mode auto'],
    ['Remote Control', '--remote-control'], ['Opus, max effort', '--model opus --effort max'], ['Worktree', '--worktree'],
    ['Safe mode', '--safe-mode'], ['Debug', '--verbose --debug'],
    ['Skip permissions (sandbox)', '--dangerously-skip-permissions'],
  ],
  Codex: [
    ['Read-only', '--sandbox read-only --ask-for-approval on-request'], ['Workspace write', ''], ['Auto review', ''],
    ['Web search', '--search'], ['Keep scrollback', '--no-alt-screen'],
    ['Full access (sandboxed machine)', '--dangerously-bypass-approvals-and-sandbox'],
  ],
  Antigravity: [
    ['Plan', '--mode plan'], ['Accept edits', '--mode accept-edits'], ['Auto', '--mode auto'], ['Sandbox', '--sandbox'],
    ['Remote Control', '--remote-control'], ['Max effort', '--effort max'],
    ['Skip permissions', '--dangerously-skip-permissions'],
  ],
};

/** The first value `read` gives that is not undefined, within the time. */
async function eventually<T>(read: () => Promise<T | undefined>, timeoutMs = 10_000): Promise<T> {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const value = await read();
    if (value !== undefined) return value;
    if (Date.now() > deadline) throw new Error(`Nothing came within ${timeoutMs} ms.`);
    await new Promise((resolve) => setTimeout(resolve, 250));
  }
}

function defaultConfig(sandbox: Parameters<typeof querySettings>[0], agent: string): string | null {
  const rows = querySettings<{ default_config_id: string | null }>(sandbox,
    'select la.default_config_id from launch_agents la where la.agent = ?', agent);
  return rows[0]?.default_config_id ?? null;
}

test.describe('Launch configurations', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('CFG-01: the page per agent; CFG-02: the ready-made configurations, none of them the default', async ({ app }) => {
    const settings = await Settings.open(app, 'Configurations');
    for (const agent of ['Claude', 'Codex', 'Antigravity']) {
      await settings.byId('configurations-agent').select(agent);
      // The previous agent's table (its "No configuration" row too) shows until the new one replaces it.
      await expect.poll(async () => (await settings.rows<ConfigRow>('configurations-rows', 'config')).map((row) => row.Name))
        .toEqual(['No configuration', ...PRESETS[agent].map(([name]) => name)]);
      const rows = await settings.rows<ConfigRow>('configurations-rows', 'config');
      expect(rows[0]).toMatchObject({ Key: 'none', Name: 'No configuration', IsDefault: true });
      for (const [name, args] of PRESETS[agent].filter(([, args]) => args.length > 0)) {
        expect(rows.find((row) => row.Name === name)?.Arguments).toBe(args);
      }
      expect(rows.filter((row) => row.IsDefault)).toHaveLength(1);
    }

    // CFG-01: the toolbar, the help, the subscriptions and what the tray sets itself.
    await settings.byId('configurations-agent').select('Claude');
    await settings.byId('config:none').byId('name').click();
    expect((await settings.byId('configurations-new').query())?.tooltip).toBe('Add a configuration');
    expect((await settings.byId('configurations-remove').query())).toMatchObject({ enabled: false, tooltip: 'Remove the configuration' });
    expect((await settings.byId('configurations-copy').query())).toMatchObject({ enabled: false, tooltip: 'Copy the configuration' });
    expect((await settings.byId('configurations-help').query())?.text).toMatch(/^The radio marks the agent's default/);
    await settings.byId('subscription-config:main').waitFor({ state: 'visible' });
    await settings.byId('configurations-tray-variables').waitFor({ state: 'visible' });
    await settings.byId('config:plan').byId('name').click();
    await settings.byId('configurations-remove').waitFor({ state: 'enabled' });
  });

  test('CFG-09: the agent\'s default is drafted, saved on OK and named on the launch line', async ({ app, sandbox }) => {
    let settings = await Settings.open(app, 'Configurations');
    await settings.byId('configurations-agent').select('Claude');
    await settings.byId('config:plan').byId('default').click();
    await settings.byId('config:plan').waitFor({ match: { 'model.IsDefault': true } });
    const choice = await settings.byId('subscription-config:main').byId('choice').waitFor({ state: 'visible' });
    const options = choice?.options as Array<{ value: string; text: string }>;
    expect(options.find((option) => option.value === choice?.selectedValue)?.text).toBe('Agent default (Plan)');
    await settings.apply.waitFor({ state: 'enabled' });
    await settings.ok.click();
    await expect.poll(() => defaultConfig(sandbox, 'claude')).toBe('plan');

    const card = await Card.open(app);
    await card.tile('main').click();
    await card.launchName.waitFor({ text: 'Claude · Main · Plan' });

    // Back to none: the column is NULL, the launch line names no configuration.
    settings = await Settings.open(app, 'Configurations');
    await settings.byId('configurations-agent').select('Claude');
    await settings.byId('config:none').byId('default').click();
    await settings.ok.click();
    await expect.poll(() => defaultConfig(sandbox, 'claude')).toBeNull();
    await (await Card.open(app)).launchName.waitFor({ text: 'Claude · Main' });
  });

  test('CFG-27: a new agent starts with the configuration\'s flags and variables', async ({ app, hub, sandbox }) => {
    const settings = await Settings.open(app, 'Configurations');
    await settings.byId('configurations-agent').select('Claude');

    // A copy of Plan with a variable, made the agent's default.
    await settings.byId('configurations-new').select('plan');
    const copy = await eventually(async () =>
      (await settings.rows<ConfigRow>('configurations-rows', 'config')).find((row) => row.Name === 'Plan (2)'));
    await settings.byId('config-add-variable').select('DISABLE_TELEMETRY');
    await settings.byId('env:DISABLE_TELEMETRY').byId('value').fill('1');
    await settings.byId(copy.id).byId('default').click();
    await settings.ok.click();
    await expect.poll(() => defaultConfig(sandbox, 'claude')).toBe(copy.Key);

    // New agent on the main tile: the terminal names the configuration; the agent gets its flags and variables.
    const card = await Card.open(app);
    await card.tile('main').click();
    await card.newAgent.click();
    const claude = await hub.waitForAgent('claude');
    expect(terminalRequests(hub)[0].arguments).toEqual(runArguments(sandbox.home, '--account', 'main', '--config', copy.Key));
    expect(claude.info.args).toEqual(expect.arrayContaining(['--permission-mode', 'plan']));
    expect(claude.info.env).toMatchObject({ DISABLE_TELEMETRY: '1', AGENTS_TRAY_ACCOUNT: 'main' });
    // The variable took effect: Claude sends no telemetry with DISABLE_TELEMETRY set.
    expect(hub.net('api.anthropic.com', '/api/event_logging')).toHaveLength(0);
    await claude.send({ type: 'exit' });
  });
});

/** Whether `items` holds `part` in a row, in order. */
function inOrder(items: readonly string[] | undefined, part: readonly string[]): boolean {
  const list = items ?? [];
  return list.some((_, start) => part.every((item, offset) => list[start + offset] === item));
}

/** Makes a configuration the agent's default in the settings' draft (OK saves it). */
async function draftDefault(settings: Settings, agent: string, configId: string): Promise<void> {
  await settings.byId('configurations-agent').select(agent);
  await settings.byId(`config:${configId}`).byId('default').click();
  await settings.byId(`config:${configId}`).waitFor({ match: { 'model.IsDefault': true } });
}

test.describe('Launch configurations reach every agent', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('CFG-28: each agent gets its flags in its own place; CFG-30: a sign-in never uses a configuration', async ({
    app, hub, sandbox,
  }) => {
    test.fixme(!isWindows && !isMac, 'KNOWN-ISSUES L13: picking an Antigravity configuration hangs the GTK head.');
    let settings = await Settings.open(app, 'Configurations');
    await draftDefault(settings, 'Codex', 'web-search');
    await draftDefault(settings, 'Antigravity', 'plan');
    await draftDefault(settings, 'Claude', 'plan');
    await settings.ok.click();
    await expect.poll(() => [defaultConfig(sandbox, 'codex'), defaultConfig(sandbox, 'antigravity'),
      defaultConfig(sandbox, 'claude')]).toEqual(['web-search', 'plan', 'plan']);

    // A second Antigravity subscription; its sign-in runs agy without the configuration (CFG-30).
    settings = await Settings.open(app, 'Subscriptions');
    await settings.byId('subscriptions-agent').select('Antigravity');
    await settings.byId('subscriptions-add').click();
    await settings.byId('folder-form-name').fill('Second');
    await settings.byId('folder-form-confirm').click();
    const signIn = await hub.nthAgent('agy', 0);
    expect(signIn.info.args).not.toContain('--mode');
    await signIn.send({ type: 'exit' });
    await settings.ok.click();

    // Antigravity: agy --gemini_dir=<folder> --mode plan.
    const folder = path.join(sandbox.dataDir, 'agy', 'second');
    const card = await Card.open(app);
    await card.tile('second').waitFor({ state: 'visible', timeoutMs: 20_000 });
    await card.tile('second').click();
    await card.newAgent.click();
    const agy = await hub.nthAgent('agy', 1);
    expect(inOrder(agy.info.args, [`--gemini_dir=${folder}`, '--mode', 'plan'])).toBe(true);
    await agy.send({ type: 'exit' });

    // Claude: a finished session resumed from Recent runs claude --resume <id> --permission-mode plan.
    await card.tile('main').click();
    await card.newAgent.click();
    const claude = await hub.nthAgent('claude', 0);
    await claude.send({ type: 'prompt', text: 'Explain the build', reply: 'It builds.', title: 'Explaining the build' });
    await claude.send({ type: 'exit' });
    const claudeRow = card.window.byId(`recent:${claude.info.sessionId}`);
    await claudeRow.waitFor({ state: 'visible', timeoutMs: 20_000 });
    await claudeRow.byId('resume').click();
    const resumed = await hub.nthAgent('claude', 1);
    expect(inOrder(resumed.info.args, ['--resume', claude.info.sessionId!, '--permission-mode', 'plan'])).toBe(true);
    await resumed.send({ type: 'exit' });

    // Codex: codex resume --search <id>, the flags between resume and the id.
    await card.tile('codex').click();
    await card.newAgent.click();
    const codex = await hub.nthAgent('codex', 0);
    await codex.send({ type: 'prompt', text: 'List the tests', reply: 'Three tests.' });
    await codex.send({ type: 'exit' });
    const codexRow = card.window.byId(`recent:${codex.info.sessionId}`);
    await codexRow.waitFor({ state: 'visible', timeoutMs: 20_000 });
    await codexRow.byId('resume').click();
    const codexResumed = await hub.nthAgent('codex', 1);
    expect(inOrder(codexResumed.info.args, ['resume', '--search', codex.info.sessionId!])).toBe(true);
    await codexResumed.send({ type: 'exit' });
  });
});

test.describe('A subscription\'s own choice', () => {
  test.use({ agents: ['claude'] });

  test('CFG-29: the subscription\'s choice wins over the agent\'s default', async ({ app, hub, sandbox }) => {
    // A second subscription, "Work", from a setup token.
    let card = await Card.open(app);
    await card.addSubscription.click();
    await card.menuItem('claude').click();
    await card.addName.fill('Work');
    await card.addToken.fill(`sk-ant-oat01-${'a'.repeat(80)}`);
    await card.addConfirm.click();
    await card.tile('work').waitFor({ state: 'visible', timeoutMs: 15_000 });

    // Claude's default Plan; Work set to No configuration.
    const settings = await Settings.open(app, 'Configurations');
    await draftDefault(settings, 'Claude', 'plan');
    const choice = await settings.byId('subscription-config:work').byId('choice').waitFor({ state: 'visible' });
    const none = (choice?.options as Array<{ value: string; text: string }>).find((option) =>
      option.text === 'No configuration');
    await settings.byId('subscription-config:work').byId('choice').select(none!.value);
    await settings.ok.click();
    await expect.poll(() => defaultConfig(sandbox, 'claude')).toBe('plan');

    card = await Card.open(app);
    await card.tile('main').click();
    await card.newAgent.click();
    const main = await hub.nthAgent('claude', 0);
    expect(terminalRequests(hub)[0].arguments).toEqual(runArguments(sandbox.home, '--account', 'main', '--config', 'plan'));
    expect(inOrder(main.info.args, ['--permission-mode', 'plan'])).toBe(true);
    await main.send({ type: 'exit' });

    await card.tile('work').click();
    await card.newAgent.click();
    const work = await hub.nthAgent('claude', 1);
    expect(terminalRequests(hub)[1].arguments).toEqual(runArguments(sandbox.home, '--account', 'work'));
    expect(work.info.args).not.toContain('--permission-mode');
    await work.send({ type: 'exit' });
  });
});
