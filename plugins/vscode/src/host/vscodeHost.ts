import * as vscode from 'vscode';
import { CLOSE_WINDOW_COMMAND, TERMINAL_ICON } from '../core/constants';
import { WorkspaceHost } from '../core/ide/helper';
import { TerminalHost, TerminalSpec } from '../core/terminal';

/** VS Code's terminal options of a spec: the spec's fields plus the tab's icon. */
export function terminalOptions(spec: TerminalSpec): vscode.TerminalOptions {
  return {
    name: spec.name,
    shellPath: spec.shellPath,
    shellArgs: [...spec.shellArgs],
    cwd: spec.cwd,
    isTransient: spec.isTransient,
    iconPath: new vscode.ThemeIcon(TERMINAL_ICON),
  };
}

/** This window's terminals and events through VS Code's API; `closeCommand` closes the window. */
export function vscodeTerminalHost(closeCommand: string = CLOSE_WINDOW_COMMAND): TerminalHost<vscode.Terminal> {
  return {
    create: (spec) => vscode.window.createTerminal(terminalOptions(spec)),
    closeWindow: () => vscode.commands.executeCommand(closeCommand),
    isOpen: (terminal) => vscode.window.terminals.includes(terminal),
    processStarted: (terminal) => terminal.processId,
    onWindowFocused: (listener) =>
      vscode.window.onDidChangeWindowState((state) => {
        if (state.focused) listener();
      }),
    onTrustGranted: (listener) => vscode.workspace.onDidGrantWorkspaceTrust(listener),
    onActiveTerminalChanged: (listener) => vscode.window.onDidChangeActiveTerminal(listener),
    onTerminalInteracted: (listener) =>
      vscode.window.onDidChangeTerminalState((terminal) => {
        if (terminal.state.isInteractedWith) listener(terminal);
      }),
    onTerminalClosed: (listener) => vscode.window.onDidCloseTerminal(listener),
  };
}

/** The file system paths of this window's workspace folders (remote and virtual folders aside). */
export function fileWorkspaceFolders(): readonly string[] {
  return (vscode.workspace.workspaceFolders ?? [])
    .filter((folder) => folder.uri.scheme === 'file')
    .map((folder) => folder.uri.fsPath);
}

/** This window's folders and their changes through VS Code's API. */
export function vscodeWorkspace(): WorkspaceHost {
  return {
    folders: fileWorkspaceFolders,
    onFoldersChanged: (listener) => vscode.workspace.onDidChangeWorkspaceFolders(() => listener()),
  };
}
