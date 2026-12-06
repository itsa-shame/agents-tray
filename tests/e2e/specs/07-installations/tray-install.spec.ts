import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { agentVersion } from '../../helpers/db';
import { exe, nativeClaude, npmPackageFile, npmShim } from '../../helpers/platform';
import { CLIENT } from '../../services/clients';

test.describe('Installations: the tray\'s install', () => {
  test.use({ agents: ['claude', 'claude:npm'] });

  test('VER-05 · the tray\'s install is drafted, saved on OK and used by new agents', cases('VER-05'), async ({
    card, hub, installations: page, sandbox,
  }) => {
    const native = nativeClaude(sandbox);
    const npmClaude = npmShim(sandbox, 'claude');
    await page.open();

    await test.step('without a choice the tray runs the agent\'s own installer\'s install', async () => {
      await page.waitForRow({ Executable: native, IsTray: true });
      await page.waitForRow({ Executable: npmClaude, IsTray: false });
    });

    await test.step('the radio drafts the choice; checking the saved one again clears the draft', async () => {
      await page.row(npmClaude).byId('tray').click();
      await page.waitForRow({ Executable: npmClaude, IsTray: true });
      expect((await page.rows()).filter((row) => row.IsTray)).toHaveLength(1);
      await page.apply.waitFor({ state: 'enabled' });
      await page.row(native).byId('tray').click();
      await page.waitForRow({ Executable: native, IsTray: true });
      await page.apply.waitFor({ state: 'disabled' });
      expect(agentVersion(sandbox, 'claude')?.install ?? null).toBeNull();
    });

    await test.step('OK saves the choice', async () => {
      await page.row(npmClaude).byId('tray').click();
      await page.apply.waitFor({ state: 'enabled' });
      await page.ok.click();
      await expect.poll(() => agentVersion(sandbox, 'claude')?.install).toBe(npmClaude);
    });

    await test.step('a new agent runs from that install: npm\'s shim starts the package\'s own executable', async () => {
      await card.open();
      await card.newAgent.click();
      const claude = await hub.waitForAgent('claude');
      expect(path.resolve(claude.info.executable ?? '')).toBe(
        npmPackageFile(sandbox, '@anthropic-ai', 'claude-code', 'bin', exe('claude')));
      expect(hub.terminalRequests()[0].arguments).toEqual(CLIENT.runArguments(sandbox.home, '--account', 'main'));
      await claude.send({ type: 'exit' });
    });
  });
});
