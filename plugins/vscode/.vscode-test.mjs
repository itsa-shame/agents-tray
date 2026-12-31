// Integration tests in a real VS Code (downloaded into .vscode-test/): `npm run test:integration`.
import { defineConfig } from '@vscode/test-cli';
import { createFixture } from './test/integration/fixture.mjs';

const fixture = createFixture();

export default defineConfig({
  label: 'integration',
  files: 'out/test/integration/**/*.test.js',
  version: 'stable',
  workspaceFolder: fixture.workspace,
  launchArgs: ['--disable-extensions'],
  env: {
    TRAIKA_DATA: fixture.data,
    TRAIKA_TEST_CLI: fixture.cli,
    TRAIKA_TEST_WORKSPACE: fixture.workspace,
    // ide.close runs this command (registered by the tests, it counts calls) instead of closing the test window.
    TRAIKA_TEST_CLOSE_COMMAND: 'traikaTest.closeWindow',
  },
  mocha: { ui: 'bdd', timeout: 30000 },
});
