import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { netCalls } from '../../helpers/net';
import { isWindows } from '../../helpers/paths';
import {
  claudeVersionsFolder, DOWNLOADS, nativeClaude, npmExecutable, npmPrefix, npmShim, ownExecutable, systemProgram,
  wingetCommand, wingetExecutable,
} from '../../helpers/platform';
import { type AgentName, PACKAGES } from '../../services/agents/agent-spec';
import { CLIENT, installMethodOptions } from '../../services/clients';
import { runCli } from '../../services/sandbox/commands';

/** An agent's install script as the page shows it. */
function scriptCommand(hubUrl: string, agent: AgentName): string {
  return `Opens a terminal running: ${CLIENT.installScriptCommand(hubUrl, agent)}`;
}

/** The version list's line once the feed answered. */
const FEED_CHECKED = { state: 'visible', contains: 'checked' } as const;

test.describe('Installations: the page', () => {

  test.describe('two agents installed, one missing', () => {
    test.use({ agents: ['claude', 'codex'], tools: isWindows ? ['winget'] : [] });

    test('VER-01 · the selected agent\'s installs; an agent without installs offers its install methods',
      cases('VER-01', 'VER-36'), async ({ hub, installations: page, sandbox }) => {
        await page.open();

        await test.step('VER-01: every agent offered, the missing one marked; the default agent\'s installs', async () => {
          // Until the page's first scan is done every agent reads "(not installed)".
          await expect.poll(() => page.agentOptions(), { timeout: 15_000 }).toEqual([
            { value: 'Claude', text: 'Claude' },
            { value: 'Codex', text: 'Codex' },
            { value: 'Antigravity', text: 'Antigravity (not installed)' },
          ]);
          const claude = await page.waitForRow({ Method: 'native installer' });
          expect((await page.agent.query())?.selectedValue).toBe('Claude');
          expect(claude).toMatchObject({ Executable: nativeClaude(sandbox), Version: '2.1.0', IsTray: true, IsOnPath: true });
          expect((await page.rows()).filter((row) => row.IsTray)).toHaveLength(1);
          expect(await page.textOf(page.installsHelp))
            .toBe('The tray starts the marked install; PATH marks the one a terminal runs.');
          await page.switchButton.waitFor({ state: 'enabled' });
          await page.uninstall.waitFor({ state: 'enabled' });
          await page.install.waitFor({ state: 'disabled' });
          await page.freeze.waitFor({ state: 'visible' });

          await page.chooseAgent('Codex');
          await page.waitForRow({
            Method: 'standalone installer', Version: '0.172.0', IsTray: true, IsOnPath: true,
            Executable: ownExecutable(sandbox, 'codex'),
          });
        });

        await test.step('VER-36: the missing agent: no table, no switch; Install… lists its methods, its own installer first', async () => {
          await page.chooseAgent('Antigravity');
          await page.notInstalled.waitFor({ state: 'visible', text: 'Not installed' });
          await page.switchButton.waitFor({ state: 'disabled' });
          await page.openInstall();
          // The methods and their commands come from the backend once the page asks.
          await expect.poll(() => page.options(page.installMethod))
            .toEqual(installMethodOptions({ value: 'Script', text: 'install script' }, false));
          expect((await page.installMethod.query())?.selectedValue).toBe('Script');
          await expect.poll(() => page.textOf(page.installHelp)).toBe(scriptCommand(hub.url, 'agy'));
          expect((await page.installRun.query())?.enabled).toBe(true);

          // The OS's package manager: WinGet (in this sandbox) runs its install; Homebrew (not here) cannot.
          if (isWindows) {
            await page.installMethod.select('WinGet');
            await page.installHelp.waitFor({
              text: `Opens a terminal running: ${wingetExecutable(sandbox)} install --id Google.AntigravityCLI --exact`,
            });
          } else if (CLIENT.osInstallMethod) {
            await page.installMethod.select(CLIENT.osInstallMethod.value);
            await page.installHelp.waitFor({ text: `${CLIENT.osInstallMethod.tool} was not found.` });
          }
          // Picking a method drafts nothing.
          expect((await page.apply.query())?.enabled).toBe(false);
          await page.closeSheet();
        });

        await test.step('Step 3: an installed agent shows its table again; back on the missing one, the recommended method', async () => {
          await page.chooseAgent('Claude');
          await page.waitForRow({ Method: 'native installer' });
          await page.install.waitFor({ state: 'disabled' });
          await page.chooseAgent('Antigravity');
          await page.openInstall();
          await page.installMethod.waitFor({ state: 'visible', match: { selectedValue: 'Script' } });
          await page.closeSheet();
        });
      });
  });

  test.describe('every install method', () => {
    // WinGet's install of Claude on Windows; elsewhere the native and npm ones.
    test.use({ agents: isWindows ? ['claude', 'claude:npm', 'claude:winget', 'codex', 'agy'] : ['claude', 'claude:npm', 'codex', 'agy'] });

    test('VER-39 · each install says what Uninstall… does, what a switch runs and which versions it offers',
      cases('VER-39', 'VER-12', 'VER-08', 'VER-09', 'VER-13', 'VER-34'), async ({ hub, installations: page, sandbox }) => {
        const npm = npmExecutable(sandbox);
        const prefix = npmPrefix(sandbox);
        const winget = wingetExecutable(sandbox);
        const native = nativeClaude(sandbox);
        const npmClaude = npmShim(sandbox, 'claude');
        const wingetClaude = wingetCommand(sandbox, PACKAGES.claude.winget, 'claude');
        await page.open();

        await test.step('Claude: each install once, under its method, at the version it reports', async () => {
          await page.waitForRow({ Executable: native, Method: 'native installer', Version: '2.1.0' });
          await page.waitForRow({ Executable: npmClaude, Method: 'npm', Version: '2.1.0' });
          if (isWindows) await page.waitForRow({ Executable: wingetClaude, Method: 'WinGet', Version: '2.1.0' });
          expect(await page.rows()).toHaveLength(isWindows ? 3 : 2);
        });

        await test.step('the real npm and WinGet\'s stand-in installed it from the hub', async () => {
          // npm: the package's document, then its tarball.
          expect(netCalls(hub, 'registry.npmjs.org').slice(0, 2)).toEqual([
            'GET registry.npmjs.org/@anthropic-ai%2fclaude-code',
            'GET registry.npmjs.org/@anthropic-ai/claude-code/-/claude-code-2.1.0.tgz',
          ]);
          expect(hub.net('registry.npmjs.org')[0].headers).toMatchObject({
            'npm-command': 'install', 'user-agent': expect.stringMatching(/^npm\/\d+\./),
          });
          // WinGet from its source: the version list, the manifest, then the installer it names.
          if (isWindows) {
            expect(netCalls(hub)).toEqual(expect.arrayContaining([
              'GET cdn.winget.microsoft.com/cache/packages/Anthropic.ClaudeCode/versionData.mszyml',
              'GET cdn.winget.microsoft.com/cache/manifests/a/Anthropic/ClaudeCode/2.1.0/Anthropic.ClaudeCode.merged.yaml',
              DOWNLOADS.claudeBuild('2.1.0'),
            ]));
            expect(hub.net('cdn.winget.microsoft.com')[0].headers['user-agent']).toMatch(/^winget-cli WindowsPackageManager/);
          }
        });

        await test.step('VER-08: where the list stands', async () => {
          await page.openSwitch();
          await page.feedStatus.waitFor(FEED_CHECKED);
          expect((await page.feedStatus.query())?.text).toMatch(/^latest 2\.1\.0 · stable 2\.0\.8 · checked \d{1,2}:\d{2}$/);
          await page.closeSheet();
        });

        await test.step('VER-39, VER-12, VER-09: each Claude install\'s uninstall and switch lines, its versions', async () => {
          const lines = [
            {
              executable: native,
              uninstall: `Uninstalling the selected install removes: ${native}, ${claudeVersionsFolder(sandbox)}`,
              switchTo: `Opens a terminal running: ${native} install 2.0.8`,
            },
            {
              executable: npmClaude,
              uninstall: `Uninstalling the selected install opens a terminal running: ${npm} uninstall --global --prefix ${prefix} @anthropic-ai/claude-code`,
              switchTo: `Opens a terminal running: ${npm} install --global --prefix ${prefix} @anthropic-ai/claude-code@2.0.8`,
            },
            ...(isWindows ? [{
              executable: wingetClaude,
              uninstall: `Uninstalling the selected install opens a terminal running: ${winget} uninstall --id Anthropic.ClaudeCode --exact`,
              switchTo: `Opens a terminal running: ${winget} install --id Anthropic.ClaudeCode --exact --version 2.0.8 --force`,
            }] : []),
          ];
          for (const line of lines) {
            await page.selectRow(line.executable);
            await page.waitForRow({ Executable: line.executable, IsSelected: true });
            await page.openUninstall();
            await page.uninstallHelp.waitFor({ text: line.uninstall });
            expect((await page.uninstallRun.query())?.enabled).toBe(true);
            await page.openSwitch();
            expect(await page.options(page.target)).toEqual([
              { value: '2.1.0', text: '2.1.0 (installed)' }, { value: '2.0.8', text: '2.0.8' }, { value: '2.0.5', text: '2.0.5' },
            ]);
            await page.selectTarget('2.0.8');
            await page.switchHelp.waitFor({ state: 'visible', text: line.switchTo });
            expect((await page.switchRun.query())?.enabled).toBe(true);
            // The installed version: nothing to run.
            await page.selectTarget('2.1.0');
            await page.switchHelp.waitFor({ state: 'hidden' });
            expect((await page.switchRun.query())?.enabled).toBe(false);
            await page.closeSheet();
          }
        });

        await test.step('Codex\'s standalone installer: its own files; a switch runs the installer for that release', async () => {
          await page.chooseAgent('Codex');
          const codex = ownExecutable(sandbox, 'codex');
          const standalone = path.join(sandbox.home, '.codex', 'packages', 'standalone');
          await page.waitForRow({ Executable: codex, Method: 'standalone installer', Version: '0.172.0' });
          await page.selectRow(codex);
          await page.openUninstall();
          await page.uninstallHelp.waitFor({
            text: `Uninstalling the selected install removes: ${standalone}, ` +
              (isWindows ? path.join(sandbox.localAppData, 'Programs', 'OpenAI', 'Codex') : codex),
          });
          await page.openSwitch();
          await page.feedStatus.waitFor(FEED_CHECKED);
          expect((await page.feedStatus.query())?.text).toMatch(/^latest 0\.172\.0 · checked \d{1,2}:\d{2}$/);
          await page.selectTarget('0.171.0');
          await page.switchHelp.waitFor({
            state: 'visible',
            text: isWindows
              ? 'Opens a terminal running: powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ' +
                `'$env:CODEX_RELEASE='\\''0.171.0'\\''; irm ${hub.url}net/chatgpt.com/codex/install.ps1 | iex'`
              : `Opens a terminal running: /bin/sh -c 'curl -fsSL ${hub.url}net/chatgpt.com/codex/install.sh | sh -s -- --release 0.171.0'`,
          });
          await page.closeSheet();
        });

        await test.step('VER-13: the Antigravity CLI\'s script install: its files; a switch swaps the binary', async () => {
          // A build winget-pkgs lists (Windows) or one seen before (none yet here).
          await page.chooseAgent('Antigravity');
          const agy = ownExecutable(sandbox, 'agy');
          await page.waitForRow({ Executable: agy, Method: 'install script', Version: '1.5.18' });
          await page.selectRow(agy);
          await page.openUninstall();
          await page.uninstallHelp.waitFor({
            text: `Uninstalling the selected install removes: ${isWindows ? path.join(sandbox.localAppData, 'agy') : agy}`,
          });
          await page.openSwitch();
          await page.feedStatus.waitFor(FEED_CHECKED);
          if (isWindows) {
            expect((await page.options(page.target)).map((option) => option.value)).toEqual(['1.5.18', '1.5.12', '1.4.9']);
            await page.selectTarget('1.5.12');
            await page.switchHelp.waitFor({ state: 'visible', contains: `replaces ${agy}, keeping the old binary` });
          } else {
            expect((await page.options(page.target)).map((option) => option.value)).toEqual(['1.5.18']);
          }
          await page.closeSheet();
        });

        await test.step('VER-09: each agent\'s feed, read from where the app reads it', async () => {
          // npm itself escapes the scope's slash; the app does not.
          expect(netCalls(hub)).toEqual(expect.arrayContaining([
            'GET registry.npmjs.org/@anthropic-ai/claude-code',
            'GET api.github.com/repos/openai/codex/git/matching-refs/tags/rust-v',
            DOWNLOADS.agyManifest(),
            ...(isWindows ? ['GET api.github.com/repos/microsoft/winget-pkgs/contents/manifests/g/Google/AntigravityCLI'] : []),
          ]));
        });

        await test.step('VER-34: agents-toolkit-cli versions prints what the page shows', async () => {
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
          expect(install('Npm', npmClaude)).toMatch(/\s2\.1\.0\s.*\[PATH\]/);
          if (isWindows) expect(install('WinGet', wingetClaude)).toMatch(/\s2\.1\.0\s/);
          expect(install('Standalone', ownExecutable(sandbox, 'codex'))).toMatch(/\[tray\].*kept: 0\.172\.0/);
          expect(install('Script', ownExecutable(sandbox, 'agy'))).toMatch(/\s1\.5\.18\s.*\[tray\]/);
          expect(printed.filter((line) => line.includes('[tray]'))).toHaveLength(3);
        });
      });
  });

  test.describe('no agents, no package managers', () => {
    test('VER-36 · each agent\'s methods and commands; a method whose tool is missing cannot run',
      cases('VER-36', 'VER-37'), async ({ hub, installations: page }) => {
        await page.open();
        expect((await page.agentOptions()).map((option) => option.text))
          .toEqual(['Claude (not installed)', 'Codex (not installed)', 'Antigravity (not installed)']);

        await test.step('VER-36: Claude\'s methods, its own installer\'s command', async () => {
          await page.chooseAgent('Claude');
          await page.openInstall();
          await expect.poll(() => page.options(page.installMethod))
            .toEqual(installMethodOptions({ value: 'Native', text: 'native installer' }, true));
          await expect.poll(() => page.textOf(page.installHelp)).toBe(scriptCommand(hub.url, 'claude'));
        });

        await test.step('VER-37: npm without Node.js and the OS\'s package manager missing cannot run', async () => {
          // A machine with npm in its system folders (/usr/bin on Linux) has it on the sandbox's PATH too.
          const machineNpm = systemProgram('npm');
          if (machineNpm) {
            test.info().annotations.push({ type: 'not checked', description: `VER-37 "npm was not found": ${machineNpm}` +
              ' is on the sandbox\'s PATH (a system folder the sandbox keeps)' });
          } else {
            await page.installMethod.select('Npm');
            await page.installHelp.waitFor({ text: 'npm was not found.' });
            expect((await page.installRun.query())?.enabled).toBe(false);
          }
          if (CLIENT.osInstallMethod) {
            await page.installMethod.select(CLIENT.osInstallMethod.value);
            await page.installHelp.waitFor({ text: `${CLIENT.osInstallMethod.tool} was not found.` });
            expect((await page.installRun.query())?.enabled).toBe(false);
          }
          await page.installMethod.select('Native');
          await page.installHelp.waitFor({ text: scriptCommand(hub.url, 'claude') });
          expect((await page.installRun.query())?.enabled).toBe(true);
          await page.closeSheet();
        });

        await test.step('VER-36: Codex\'s methods, its standalone installer\'s command', async () => {
          await page.chooseAgent('Codex');
          await page.openInstall();
          await expect.poll(() => page.options(page.installMethod))
            .toEqual(installMethodOptions({ value: 'Standalone', text: 'standalone installer' }, true));
          await page.installHelp.waitFor({ text: scriptCommand(hub.url, 'codex') });
        });
      });
  });
});
