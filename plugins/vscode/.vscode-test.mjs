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
    AGENTS_TOOLKIT_DATA: fixture.data,
    AGENTS_TOOLKIT_TEST_CLI: fixture.cli,
    AGENTS_TOOLKIT_TEST_WORKSPACE: fixture.workspace,
    // ide.close runs this command (registered by the tests, it counts calls) instead of closing the test window.
    AGENTS_TOOLKIT_TEST_CLOSE_COMMAND: 'agentsToolkitTest.closeWindow',
  },
  mocha: { ui: 'bdd', timeout: 30000 },
});
