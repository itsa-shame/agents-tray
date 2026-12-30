import { Methods, OpenReasons, PROTOCOL_VERSION, REVEAL_RETRY_DELAYS_MS, REVEAL_WINDOW_MS } from '../constants';
import { LaunchRegistry } from '../registry';
import { createRevealer, RevealOptions } from '../reveal';
import { reply, RpcPeer } from '../rpc/peer';
import { createTerminalStarter, TerminalHandle, TerminalHost } from '../terminal';
import { Clock, Disposable, Logger } from '../types';
import { openLaunch } from './openLaunch';
import { launchParam } from './params';
import { createWindowCloser } from './windowCloser';

export const DEFAULT_REVEAL: RevealOptions = { retryDelaysMs: REVEAL_RETRY_DELAYS_MS, windowMs: REVEAL_WINDOW_MS };

/** This window's folders (VS Code's API in the extension, a fake in tests). */
export interface WorkspaceHost {
  /** The workspace folders' file system paths. */
  folders(): readonly string[];
  onFoldersChanged(listener: () => void): Disposable;
}

/** `ide.attach`'s parameters. */
export interface AttachParams {
  readonly protocol: number;
  readonly app: string;
  readonly pid: number;
  readonly plugin: string;
  readonly ide: string;
  readonly folders: readonly string[];
  readonly launches: readonly string[];
}

export interface IdeHelperOptions<T extends TerminalHandle> {
  /** The launch method code of this build (`vscode`, `vscode-insiders`, `vscodium`, `cursor`). */
  readonly appId: string;
  readonly platform: NodeJS.Platform;
  /** The extension host's process. */
  readonly pid: number;
  readonly pluginVersion: string;
  readonly ideVersion: string;
  readonly host: TerminalHost<T>;
  readonly workspace: WorkspaceHost;
  readonly clock: Clock;
  readonly logger: Logger;
  readonly reveal?: RevealOptions;
  /** Tells the user (an error notification in VS Code). */
  notifyError(message: string): void;
}

/** The helper's side of a connection: what it says when it attaches, what it answers, what it reports. */
export interface IdeHelper<T> extends Disposable {
  readonly launches: LaunchRegistry<T>;
  /** Registers the answers to `ide.open`, `ide.focus` and `ide.close` on a new connection. */
  configure(peer: RpcPeer): void;
  attachParams(): AttachParams;
  /**
   * The connection attached with `sent` (notifications go to it from now on), or ended (undefined). Folders or tabs
   * that changed while the attach was on its way are reported at once.
   */
  attached(peer: RpcPeer | undefined, sent?: AttachParams): void;
}

export function createIdeHelper<T extends TerminalHandle>(options: IdeHelperOptions<T>): IdeHelper<T> {
  const { host, workspace, logger } = options;
  const launches = new LaunchRegistry<T>();
  const revealer = createRevealer(host, options.clock, options.reveal ?? DEFAULT_REVEAL, logger);
  const start = createTerminalStarter(host, launches, revealer);
  const closeWindow = createWindowCloser(() => host.closeWindow(), logger);
  let current: RpcPeer | undefined;

  const notify = (method: string, params: object): void => {
    if (current !== undefined) void current.notify(method, params);
  };
  const reportFolders = (): void => notify(Methods.folders, { folders: [...workspace.folders()] });
  const reportClosed = (id: string): void => notify(Methods.tabClosed, { launch: id });

  const subscriptions: readonly Disposable[] = [
    workspace.onFoldersChanged(reportFolders),
    host.onTerminalClosed((terminal) =>
      launches.remove(terminal).forEach((id) => {
        logger.info(`The tab of launch ${id} closed.`);
        reportClosed(id);
      })),
  ];

  const configure = (peer: RpcPeer): void => {
    peer.onRequest(Methods.open, (params) => {
      const result = openLaunch(params, {
        platform: options.platform,
        launches,
        folders: () => workspace.folders(),
        start,
      });
      if (result.opened) logger.info(`Opened a tab for launch ${launchParam(params)}.`);
      else if (result.reason === OpenReasons.folderNotOpen) logger.info(result.message);
      else {
        logger.error(result.message);
        options.notifyError(`Agents Toolkit: the agent did not start. ${result.message}`);
      }
      return reply(result);
    });
    peer.onRequest(Methods.focus, (params) => {
      const terminal = launches.terminalOf(launchParam(params));
      terminal?.show(false);
      return reply({ shown: terminal !== undefined });
    });
    peer.onRequest(Methods.close, (params) => {
      const launch = launchParam(params);
      if (!launches.knows(launch)) return reply({ closing: false });
      return reply({ closing: true }, () => {
        logger.info(`Launch ${launch} was stopped: closing its tab and this window.`);
        launches.terminalOf(launch)?.dispose();
        closeWindow();
      });
    });
  };

  const attachParams = (): AttachParams => ({
    protocol: PROTOCOL_VERSION,
    app: options.appId,
    pid: options.pid,
    plugin: options.pluginVersion,
    ide: options.ideVersion,
    folders: [...workspace.folders()],
    launches: [...launches.ids()],
  });

  const attached = (peer: RpcPeer | undefined, sent?: AttachParams): void => {
    current = peer;
    if (peer === undefined || sent === undefined) return;
    const now = attachParams();
    if (now.folders.join('\n') !== sent.folders.join('\n')) reportFolders();
    sent.launches.filter((id) => !launches.knows(id)).forEach(reportClosed);
  };

  return {
    launches,
    configure,
    attachParams,
    attached,
    dispose(): void {
      current = undefined;
      subscriptions.forEach((subscription) => subscription.dispose());
      revealer.dispose();
    },
  };
}
