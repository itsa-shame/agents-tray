import * as path from 'node:path';
import { runCli } from '../lib/agents';
import { netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import { isWindows } from '../lib/paths';
import { scriptCommandLine, VersionsPage } from '../lib/versionsPage';

/** An install script's line as the page shows it. */
function scriptCommand(hubUrl: string, url: string): string {
  return `Opens a terminal running: ${scriptCommandLine(hubUrl, url)}`;
}

test.describe('Installations page', () => {
  test.skip(!isWindows, 'Windows paths and tools; Linux and macOS come with their heads (phase 6).');

  test.describe('two agents installed, one missing', () => {
    test.use({ agents: ['claude', 'codex'], tools: ['winget'] });

    test('VER-01: the selected agent\'s installs; VER-36: an agent without installs offers its install methods', async ({
      app, hub, sandbox,
    }) => {
      const page = await VersionsPage.open(app);

      // VER-01: every agent is offered, the missing one marked; the page starts on the default agent.
      expect(await page.agentOptions()).toEqual([
        { value: 'Claude', text: 'Claude' },
        { value: 'Codex', text: 'Codex' },
        { value: 'Antigravity', text: 'Antigravity (not installed)' },
      ]);
      const claude = await page.waitForRow({ Method: 'native installer' });
      expect((await page.agent.query())?.selectedValue).toBe('Claude');
      expect(claude).toMatchObject({
        Executable: path.join(sandbox.home, '.local', 'bin', 'claude.exe'), Version: '2.1.0', IsTray: true, IsOnPath: true,
      });
      expect((await page.rows()).filter((row) => row.IsTray)).toHaveLength(1);
      expect(await page.textOf(page.installsHelp))
        .toBe('The tray starts the marked install; PATH marks the one a terminal runs.');
      await page.target.waitFor({ state: 'visible' });
      await page.switchButton.waitFor({ state: 'attached' });
      await page.freeze.waitFor({ state: 'visible' });

      await page.chooseAgent('Codex');
      await page.waitForRow({
        Method: 'standalone installer', Version: '0.172.0', IsTray: true, IsOnPath: true,
        Executable: path.join(sandbox.localAppData, 'Programs', 'OpenAI', 'Codex', 'bin', 'codex.exe'),
      });

      // VER-36: the missing agent: no table, no Version section; its methods, its own installer first and picked.
      await page.chooseAgent('Antigravity');
      await page.notInstalled.waitFor({ state: 'visible', text: 'Not installed' });
      await page.target.waitFor({ state: 'hidden' });
      expect(await page.options(page.installMethod)).toEqual([
        { value: 'Script', text: 'install script (recommended)' },
        { value: 'WinGet', text: 'WinGet' },
      ]);
      expect((await page.installMethod.query())?.selectedValue).toBe('Script');
      expect(await page.textOf(page.installHelp))
        .toBe(scriptCommand(hub.url, 'https://antigravity.google/cli/install.ps1'));
      expect((await page.install.query())?.enabled).toBe(true);

      await page.installMethod.select('WinGet');
      const winget = path.join(sandbox.localAppData, 'Microsoft', 'WindowsApps', 'winget.exe');
      await page.installHelp.waitFor({
        text: `Opens a terminal running: ${winget} install --id Google.AntigravityCLI --exact`,
      });
      // Picking a method drafts nothing.
      expect((await page.apply.query())?.enabled).toBe(false);

      // Step 3: an installed agent shows its table again; back on the missing one, the recommended method.
      await page.chooseAgent('Claude');
      await page.waitForRow({ Method: 'native installer' });
      await page.installMethod.waitFor({ state: 'hidden' });
      await page.chooseAgent('Antigravity');
      await page.installMethod.waitFor({ state: 'visible', match: { selectedValue: 'Script' } });
    });
  });

  test.describe('every install method', () => {
    test.use({ agents: ['claude', 'claude:npm', 'claude:winget', 'codex', 'agy'] });

    test('VER-39: each install says what Uninstall… does; VER-12: what a switch runs; VER-08, VER-09: the version list', async ({
      app, hub, sandbox,
    }) => {
      const npm = path.join(sandbox.programFiles, 'nodejs', 'npm.cmd');
      const npmPrefix = path.join(sandbox.appData, 'npm');
      const winget = path.join(sandbox.localAppData, 'Microsoft', 'WindowsApps', 'winget.exe');
      const native = path.join(sandbox.home, '.local', 'bin', 'claude.exe');
      const npmShim = path.join(npmPrefix, 'claude.cmd');
      const wingetLink = path.join(sandbox.localAppData, 'Microsoft', 'WinGet', 'Links', 'claude.exe');
      const page = await VersionsPage.open(app);

      // Claude: three installs, each once, under its method, at the version it reports.
      await page.waitForRow({ Executable: native, Method: 'native installer', Version: '2.1.0' });
      await page.waitForRow({ Executable: npmShim, Method: 'npm', Version: '2.1.0' });
      await page.waitForRow({ Executable: wingetLink, Method: 'WinGet', Version: '2.1.0' });
      expect(await page.rows()).toHaveLength(3);

      // The real npm installed it from the hub as its registry: the package's document, then its tarball.
      expect(netCalls(hub, 'registry.npmjs.org').slice(0, 2)).toEqual([
        'GET registry.npmjs.org/@anthropic-ai%2fclaude-code',
        'GET registry.npmjs.org/@anthropic-ai/claude-code/-/claude-code-2.1.0.tgz',
      ]);
      expect(hub.net('registry.npmjs.org')[0].headers).toMatchObject({
        'npm-command': 'install', 'user-agent': expect.stringMatching(/^npm\/\d+\./),
      });
      // WinGet (the stand-in) from its source: the version list, the manifest, then the installer it names.
      expect(netCalls(hub)).toEqual(expect.arrayContaining([
        'GET cdn.winget.microsoft.com/cache/packages/Anthropic.ClaudeCode/versionData.mszyml',
        'GET cdn.winget.microsoft.com/cache/manifests/a/Anthropic/ClaudeCode/2.1.0/Anthropic.ClaudeCode.merged.yaml',
        'GET downloads.claude.ai/claude-code-releases/2.1.0/win32-x64/claude.exe',
      ]));
      expect(hub.net('cdn.winget.microsoft.com')[0].headers['user-agent']).toMatch(/^winget-cli WindowsPackageManager/);

      // VER-08: where the list stands; VER-09: newest first, the install's own version marked.
      await page.feedStatus.waitFor({ state: 'visible', contains: 'checked' });
      expect((await page.feedStatus.query())?.text).toMatch(/^latest 2\.1\.0 · stable 2\.0\.8 · checked \d{1,2}:\d{2}$/);

      const lines = [
        {
          executable: native,
          uninstall: `Uninstalling the selected install removes: ${native}, ${path.join(sandbox.home, '.local', 'share', 'claude')}`,
          switchTo: `Opens a terminal running: ${native} install 2.0.8`,
        },
        {
          executable: npmShim,
          uninstall: `Uninstalling the selected install opens a terminal running: ${npm} uninstall --global --prefix ${npmPrefix} @anthropic-ai/claude-code`,
          switchTo: `Opens a terminal running: ${npm} install --global --prefix ${npmPrefix} @anthropic-ai/claude-code@2.0.8`,
        },
        {
          executable: wingetLink,
          uninstall: `Uninstalling the selected install opens a terminal running: ${winget} uninstall --id Anthropic.ClaudeCode --exact`,
          switchTo: `Opens a terminal running: ${winget} install --id Anthropic.ClaudeCode --exact --version 2.0.8 --force`,
        },
      ];
      for (const line of lines) {
        await page.row(line.executable).byId('path').click();
        await page.waitForRow({ Executable: line.executable, IsSelected: true });
        await page.uninstallHelp.waitFor({ text: line.uninstall });
        expect((await page.uninstall.query())?.enabled).toBe(true);
        expect(await page.options(page.target)).toEqual([
          { value: '2.1.0', text: '2.1.0 (installed)' }, { value: '2.0.8', text: '2.0.8' }, { value: '2.0.5', text: '2.0.5' },
        ]);
        await page.selectTarget('2.0.8');
        await page.switchHelp.waitFor({ state: 'visible', text: line.switchTo });
        expect((await page.switchButton.query())?.enabled).toBe(true);
        // The installed version: nothing to run.
        await page.selectTarget('2.1.0');
        await page.switchHelp.waitFor({ state: 'hidden' });
        expect((await page.switchButton.query())?.enabled).toBe(false);
      }

      // Codex's standalone installer: its own files; a switch runs the installer with CODEX_RELEASE.
      await page.chooseAgent('Codex');
      const codex = path.join(sandbox.localAppData, 'Programs', 'OpenAI', 'Codex', 'bin', 'codex.exe');
      await page.waitForRow({ Executable: codex, Method: 'standalone installer', Version: '0.172.0' });
      await page.row(codex).byId('path').click();
      await page.uninstallHelp.waitFor({
        text: `Uninstalling the selected install removes: ${path.join(sandbox.home, '.codex', 'packages', 'standalone')}, ` +
          path.join(sandbox.localAppData, 'Programs', 'OpenAI', 'Codex'),
      });
      await page.feedStatus.waitFor({ state: 'visible', contains: 'checked' });
      expect((await page.feedStatus.query())?.text).toMatch(/^latest 0\.172\.0 · checked \d{1,2}:\d{2}$/);
      await page.selectTarget('0.171.0');
      await page.switchHelp.waitFor({
        state: 'visible',
        text: 'Opens a terminal running: powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ' +
          `'$env:CODEX_RELEASE='\\''0.171.0'\\''; irm ${hub.url}net/chatgpt.com/codex/install.ps1 | iex'`,
      });

      // The Antigravity CLI's install script: its folder; a switch swaps the binary (VER-13).
      await page.chooseAgent('Antigravity');
      const agy = path.join(sandbox.localAppData, 'agy', 'bin', 'agy.exe');
      await page.waitForRow({ Executable: agy, Method: 'install script', Version: '1.5.18' });
      await page.row(agy).byId('path').click();
      await page.uninstallHelp.waitFor({
        text: `Uninstalling the selected install removes: ${path.join(sandbox.localAppData, 'agy')}`,
      });
      await page.feedStatus.waitFor({ state: 'visible', contains: 'checked' });
      expect((await page.options(page.target)).map((option) => option.value)).toEqual(['1.5.18', '1.5.12', '1.4.9']);
      await page.selectTarget('1.5.12');
      await page.switchHelp.waitFor({ state: 'visible', contains: `replaces ${agy}, keeping the old binary` });

      // What the page fetched: each agent's feed, from where the app reads it (npm itself escapes the scope's slash).
      expect(netCalls(hub)).toEqual(expect.arrayContaining([
        'GET registry.npmjs.org/@anthropic-ai/claude-code',
        'GET api.github.com/repos/openai/codex/git/matching-refs/tags/rust-v',
        'GET antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/windows_amd64.json',
        'GET api.github.com/repos/microsoft/winget-pkgs/contents/manifests/g/Google/AntigravityCLI',
      ]));

      // VER-34: `agents-tray-cli versions` prints what the page shows: every install, the tray's, PATH's, kept ones.
      const cli = await runCli(sandbox, ['versions']);
      expect(cli.status).toBe(0);
      const printed = cli.stdout.split(/\r?\n/);
      const install = (method: string, executable: string) =>
        printed.find((line) => new RegExp(`^\\s+${method}\\s`).test(line) && line.includes(executable));
      expect(printed).toEqual(expect.arrayContaining([
        expect.stringMatching(/^Claude: updates on \(/),
        expect.stringMatching(/^Codex: updates on \(/),
        expect.stringMatching(/^Antigravity: updates on \(/),
      ]));
      expect(install('Native', native)).toMatch(/\s2\.1\.0\s.*\[tray\]/);
      // The npm prefix comes before the native launcher's folder on PATH here.
      expect(install('Npm', npmShim)).toMatch(/\s2\.1\.0\s.*\[PATH\]/);
      expect(install('WinGet', wingetLink)).toMatch(/\s2\.1\.0\s/);
      expect(install('Standalone', codex)).toMatch(/\[tray\].*kept: 0\.172\.0/);
      expect(install('Script', agy)).toMatch(/\s1\.5\.18\s.*\[tray\]/);
      expect(printed.filter((line) => line.includes('[tray]'))).toHaveLength(3);
    });
  });

  test.describe('no agents, no package managers', () => {
    test('VER-36: each agent\'s methods and commands; VER-37: a method whose tool is missing cannot run', async ({
      app, hub,
    }) => {
      const page = await VersionsPage.open(app);
      expect((await page.agentOptions()).map((option) => option.text))
        .toEqual(['Claude (not installed)', 'Codex (not installed)', 'Antigravity (not installed)']);

      await page.chooseAgent('Claude');
      expect(await page.options(page.installMethod)).toEqual([
        { value: 'Native', text: 'native installer (recommended)' },
        { value: 'Npm', text: 'npm' },
        { value: 'WinGet', text: 'WinGet' },
      ]);
      expect(await page.textOf(page.installHelp)).toBe(scriptCommand(hub.url, 'https://claude.ai/install.ps1'));

      // VER-37: npm without Node.js, WinGet without App Installer.
      await page.installMethod.select('Npm');
      await page.installHelp.waitFor({ text: 'npm was not found.' });
      expect((await page.install.query())?.enabled).toBe(false);
      await page.installMethod.select('WinGet');
      await page.installHelp.waitFor({ text: 'winget was not found.' });
      expect((await page.install.query())?.enabled).toBe(false);
      await page.installMethod.select('Native');
      await page.installHelp.waitFor({ text: scriptCommand(hub.url, 'https://claude.ai/install.ps1') });
      expect((await page.install.query())?.enabled).toBe(true);

      await page.chooseAgent('Codex');
      expect(await page.options(page.installMethod)).toEqual([
        { value: 'Standalone', text: 'standalone installer (recommended)' },
        { value: 'Npm', text: 'npm' },
        { value: 'WinGet', text: 'WinGet' },
      ]);
      await page.installHelp.waitFor({ text: scriptCommand(hub.url, 'https://chatgpt.com/codex/install.ps1') });
    });
  });
});
