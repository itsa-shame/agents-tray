// The extension in a real VS Code against a fake backend on the real channel of a temporary data folder.
import * as assert from 'assert/strict';
import * as fs from 'fs';
import * as path from 'path';
import * as vscode from 'vscode';
import { FakeBackend } from './fakeBackend';
import { EXTENSION_ID, fixture, newId, openParams, sleep, terminalTitled, waitFor } from './helpers';

const sameFolder = (a: string, b: string): boolean =>
  process.platform === 'win32' ? path.resolve(a).toLowerCase() === path.resolve(b).toLowerCase() : path.resolve(a) === path.resolve(b);

describe('Agents Toolkit Launcher against a backend', () => {
  let backend: FakeBackend;
  let closeCalls = 0;
  const disposables: vscode.Disposable[] = [];
  const opened: vscode.Terminal[] = [];

  /** Opens a launch through ide.open and returns its id and terminal. */
  async function open(): Promise<{ launch: string; terminal: vscode.Terminal }> {
    const launch = newId();
    const params = openParams(launch);
    assert.deepEqual(await backend.request('ide.open', params), { opened: true });
    const terminal = await waitFor(() => terminalTitled(String(params.title)), `a terminal titled "${String(params.title)}"`);
    opened.push(terminal);
    return { launch, terminal };
  }

  before(async () => {
    disposables.push(vscode.commands.registerCommand(fixture.closeCommand, () => {
      closeCalls += 1;
    }));
    backend = await FakeBackend.start(fixture.data);
    const extension = vscode.extensions.getExtension(EXTENSION_ID);
    assert.ok(extension, `${EXTENSION_ID} is loaded`);
    await extension.activate();
    await backend.until(() => backend.attaches.length > 0, 'ide.attach'); // the extension tries every 2 s
  });

  after(async () => {
    opened.forEach((terminal) => terminal.dispose());
    disposables.forEach((disposable) => disposable.dispose());
    await backend.stop();
  });

  it('carries its icon for the Extensions view and the Details page', () => {
    const extension = vscode.extensions.getExtension(EXTENSION_ID)!;
    const icon = extension.packageJSON.icon as string | undefined;
    assert.equal(icon, 'media/icon.png');
    assert.ok(fs.existsSync(vscode.Uri.joinPath(extension.extensionUri, icon).fsPath), 'the icon file is there');
  });

  it('attaches with protocol 1, its app, process, versions and this window\'s folder', () => {
    const attach = backend.attaches[0]!;
    const extension = vscode.extensions.getExtension(EXTENSION_ID)!;
    assert.equal(attach.protocol, 1);
    assert.equal(attach.app, 'vscode');
    assert.equal(attach.pid, process.pid, 'the extension host');
    assert.equal(attach.plugin, extension.packageJSON.version);
    assert.equal(attach.ide, vscode.version);
    const folders = attach.folders as string[];
    assert.equal(folders.length, 1);
    assert.ok(sameFolder(folders[0]!, fixture.workspace), `${folders[0]} is the workspace`);
    assert.deepEqual(attach.launches, []);
  });

  it('ide.open opens a transient terminal titled as asked, shown, running the CLI', async () => {
    const { launch, terminal } = await open();
    const options = terminal.creationOptions as vscode.TerminalOptions;
    assert.equal(options.isTransient, true, 'created transient: VS Code never persists or revives it');
    assert.equal(options.shellPath, fixture.cli);
    assert.deepEqual(options.shellArgs, ['run', '--cwd', fixture.workspace, '--launch', launch]);
    await waitFor(() => vscode.window.activeTerminal === terminal, 'the new terminal to be the active one');
    const pid = await terminal.processId;
    assert.ok(pid !== undefined && pid > 0, 'the fake CLI runs');
  });

  it('ide.open answers folderNotOpen for another folder and refused for another program', async () => {
    const before = vscode.window.terminals.length;
    const elsewhere = await backend.request('ide.open', openParams(newId(), { folder: path.join(fixture.data, 'elsewhere') }));
    assert.equal((elsewhere as { reason: string }).reason, 'folderNotOpen');
    const other = await backend.request('ide.open', openParams(newId(), { command: [process.execPath, 'run'] }));
    assert.equal((other as { reason: string }).reason, 'refused');
    await sleep(500);
    assert.equal(vscode.window.terminals.length, before);
  });

  it('ide.focus makes the launch\'s terminal the active one, and answers false for another launch', async () => {
    const { launch, terminal } = await open();
    await waitFor(() => vscode.window.activeTerminal === terminal, 'the new terminal to be the active one');
    // A program of its own: a terminal on the default profile waits for VS Code to detect the shells, which on a fresh
    // download can take longer than the test waits.
    const other = vscode.window.createTerminal({
      name: 'Other terminal',
      shellPath: fixture.cli,
      shellArgs: ['run'],
      cwd: fixture.workspace,
      isTransient: true,
    });
    opened.push(other);
    // Shown until it is the active one: in a fresh VS Code on Xvfb a show sent while the terminal is still being created
    // can be lost (a CI run once waited the full 15 s for it).
    await waitFor(() => {
      if (vscode.window.activeTerminal !== other) other.show(false);
      return vscode.window.activeTerminal === other;
    }, 'the other terminal to be the active one');

    assert.deepEqual(await backend.request('ide.focus', { launch }), { shown: true });
    await waitFor(() => vscode.window.activeTerminal === terminal, 'our terminal to be the active one again');
    assert.deepEqual(await backend.request('ide.focus', { launch: newId() }), { shown: false });
  });

  it('reports ide.tabClosed when an agent\'s tab closes', async () => {
    const { launch, terminal } = await open();
    terminal.dispose();
    await backend.until(() => backend.notifications.some((n) => n.method === 'ide.tabClosed' && n.params.launch === launch),
      'ide.tabClosed');
  });

  it('ide.close answers closing, disposes the tab, runs the close command once and reports the tab closed', async () => {
    const { launch, terminal } = await open();
    const calls = closeCalls;

    assert.deepEqual(await backend.request('ide.close', { launch }), { closing: true });

    await waitFor(() => !vscode.window.terminals.includes(terminal), 'the agent\'s terminal closed');
    await waitFor(() => closeCalls === calls + 1, 'the close command to run');
    await backend.until(() => backend.notifications.some((n) => n.method === 'ide.tabClosed' && n.params.launch === launch),
      'ide.tabClosed after ide.close');
    await sleep(1000);
    assert.equal(closeCalls, calls + 1, 'the close command ran once');
    assert.deepEqual(await backend.request('ide.close', { launch: newId() }), { closing: false });
  });

  it('attaches again after the connection drops, reporting the launches it still runs', async () => {
    const { launch } = await open();
    const attaches = backend.attaches.length;

    backend.drop();

    await backend.until(() => backend.attaches.length > attaches, 'a second ide.attach', 10000);
    const again = backend.attaches[backend.attaches.length - 1]!;
    assert.ok((again.launches as string[]).includes(launch), `${launch} is reported again`);
    assert.deepEqual(await backend.request('ide.focus', { launch }), { shown: true });
  });
});
