// The integration run's scratch folders, made before VS Code starts (.vscode-test.mjs):
//   data/       the tray's data folder, given to the extension through AGENTS_TOOLKIT_DATA
//   workspace/  the folder VS Code opens; run.js in it keeps the fake CLI waiting
//   bin/        agents-toolkit-cli(.exe): a copy (or hard link) of the Node binary running the tests, so the extension's
//               "tray CLI with run" rule accepts it. `agents-toolkit-cli run --cwd ... --launch ...` started in workspace/
//               makes Node load ./run.js, which just waits.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const PREFIX = 'agents-toolkit-launcher-it-';
const STALE_AFTER_MS = 60 * 60 * 1000;
const WAITER = '// The fake tray CLI: waits until its terminal is closed.\nsetInterval(() => {}, 1 << 30);\n';

/** Removes scratch folders of earlier runs (older than an hour, so a parallel run keeps its own). */
function removeOldFixtures() {
  const temp = os.tmpdir();
  for (const name of fs.readdirSync(temp).filter((entry) => entry.startsWith(PREFIX))) {
    const folder = path.join(temp, name);
    try {
      if (Date.now() - fs.statSync(folder).mtimeMs > STALE_AFTER_MS) fs.rmSync(folder, { recursive: true, force: true });
    } catch (error) {
      console.warn(`Could not remove the old fixture ${folder}: ${error.message}`);
    }
  }
}

function linkOrCopy(source, target) {
  try {
    fs.linkSync(source, target);
  } catch {
    fs.copyFileSync(source, target); // another volume, or no right to link: a copy works as well
  }
}

export function createFixture() {
  removeOldFixtures();
  const root = fs.mkdtempSync(path.join(os.tmpdir(), PREFIX));
  const data = path.join(root, 'data');
  const workspace = path.join(root, 'workspace');
  const bin = path.join(root, 'bin');
  for (const folder of [data, workspace, bin]) fs.mkdirSync(folder, { recursive: true });

  fs.writeFileSync(path.join(workspace, 'run.js'), WAITER);
  const cli = path.join(bin, process.platform === 'win32' ? 'agents-toolkit-cli.exe' : 'agents-toolkit-cli');
  linkOrCopy(process.execPath, cli);
  return { root, data, workspace, cli };
}
