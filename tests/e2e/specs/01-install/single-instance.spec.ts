import { spawn } from 'node:child_process';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { exitCode } from '../../helpers/process';
import { CLIENT } from '../../services/clients';
import { processEnv } from '../../services/sandbox/environment';

const SECOND_START_TIMEOUT_MS = 30_000;

test.describe('Single instance', () => {
  test('INS-23 · a second start opens the running app\'s card and ends at once', cases('INS-23'), async ({
    app, card, sandbox,
  }) => {
    const shown = () => app.journal({ action: 'card-shown' }).length;
    expect(shown()).toBe(0);

    const second = spawn(CLIENT.executable(), [], { cwd: sandbox.home, env: processEnv(sandbox), stdio: 'ignore' });
    expect(await exitCode(second, SECOND_START_TIMEOUT_MS, 'The second start')).toBe(0);

    // The running app showed its card; it still runs, the only one.
    await expect.poll(shown).toBe(1);
    await card.settings.waitFor({ state: 'visible' });
    expect(app.process.exitCode).toBeNull();
  });
});
