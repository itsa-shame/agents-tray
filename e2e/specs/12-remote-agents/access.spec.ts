import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { PLAYED_BACKEND } from '../../services/remote/fake-server';
import { readIfThere } from '../../services/remote/git-repo';
import { mappedServer } from '../../services/remote/server-launch';
import { addClaudeServer, mainFolders, readSkill, setClaudeServerEnv, writeSkill } from '../../services/toolkit/toolkit-files';

/**
 * What a server gets of this computer's (docs/testing/windows/12-remote-agents.md REM-32; docs/server-access/PLAN.md):
 * nothing by itself, then what the user ticks when an agent starts there, taken back once its session ended.
 */
test.use({ remote: true, agents: ['claude'] });

const NAME = 'build box';
const KEY = 'made-up-key-0123456789';
/** A pass follows an answer at once and an ended session at the next scan. */
const PASS = { timeout: 60_000 } as const;
/** The card hides when the question opens; a click on the icon right after that is taken for the one that hid it. */
const REOPEN_MS = 700;

test.describe('Remote agents: what a server may have', () => {
  test('REM-32 · New agent on a server asks what it may have; the ticked goes there and is taken back after the session',
    cases('REM-32'), async ({ api, app, card, hub, server, serverAccess, settings, sandbox }) => {
      test.setTimeout(300_000);
      const here = mainFolders(sandbox).claude;
      const there = path.join(server.home, '.claude');
      const config = (): string => readIfThere(path.join(server.home, '.claude.json')) ?? '';
      writeSkill(here, 'review', 'Review the diff.');
      addClaudeServer(sandbox, 'docs', 'npx', ['server-docs']);
      addClaudeServer(sandbox, 'tracker', 'npx', ['server-tracker']);
      setClaudeServerEnv(sandbox, 'tracker', { TRACKER_KEY: KEY });
      const mapped = await mappedServer(api, server, sandbox, NAME);
      await settings.open('Toolkit');
      await settings.toolkit.turnOn();
      await settings.window.close();
      const openAgain = async (): Promise<void> => {
        await new Promise((done) => setTimeout(done, REOPEN_MS));
        // A window of the app's own hides the card; Linux still lists a hidden one.
        if (app.journal({ action: 'card-hidden' }).length >= app.journal({ action: 'card-shown' }).length) await card.open();
      };
      await card.open();
      await card.serverTile(mapped.machine.id, 'main').click();

      await test.step('nothing is ticked at first; the server with a key says so; Cancel starts nothing', async () => {
        await card.newAgentIn(mapped.folder);
        expect(await serverAccess.waitOpen()).toBe(`What ${NAME} may have`);
        for (const box of [serverAccess.server('docs'), serverAccess.server('tracker'), serverAccess.guides]) {
          expect((await box.query())?.isChecked).toBe(false);
        }
        expect(String((await serverAccess.server('tracker').query())?.detail ?? '')).toContain('key or a token');
        expect(String((await serverAccess.server('docs').query())?.detail ?? '')).toBe('');
        await serverAccess.cancel.click();
        await serverAccess.waitClosed();
        expect(hub.agentsOf('claude')).toHaveLength(0);
        expect(config()).not.toContain(KEY);
      });

      const agent = await test.step('the ticked goes there before the agent starts, and nothing else', async () => {
        await openAgain();
        await card.newAgentIn(mapped.folder);
        await serverAccess.waitOpen();
        await serverAccess.server('tracker').click();
        await serverAccess.confirm.click();
        await serverAccess.waitClosed();
        const started = await hub.waitForAgent('claude', 90_000);
        if (!PLAYED_BACKEND) {
          expect(config()).toContain(KEY);
          expect(config()).not.toContain('server-docs');
          expect(readSkill(there, 'review')).toBeNull();
        }
        return started;
      });

      await test.step('asked again, the last answer is ticked', async () => {
        await openAgain();
        await card.newAgentIn(mapped.folder);
        await serverAccess.waitOpen();
        expect((await serverAccess.server('tracker').query())?.isChecked).toBe(true);
        expect((await serverAccess.server('docs').query())?.isChecked).toBe(false);
        await serverAccess.cancel.click();
        await serverAccess.waitClosed();
      });

      await test.step('the session stopped: the server with the key goes from there', async () => {
        await openAgain();
        const row = card.session(agent.info.sessionId!);
        await row.waitFor({ state: 'visible', timeoutMs: 30_000 });
        await row.hover();
        await row.byId('stop').click();
        await app.dialogs.waitFor();
        await app.dialogs.answer('Stop');
        await row.waitFor({ state: 'detached', timeoutMs: 30_000 });
        if (!PLAYED_BACKEND) await expect.poll(config, PASS).not.toContain(KEY);
      });
    });
});
