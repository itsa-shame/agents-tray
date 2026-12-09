import { MessageTransport } from '../rpc/transport';
import { TerminalHandle } from '../terminal';
import { Disposable } from '../types';
import { Connector, startConnector } from './connector';
import { createIdeHelper, IdeHelper, IdeHelperOptions } from './helper';

export interface StartOptions<T extends TerminalHandle> extends IdeHelperOptions<T> {
  /** The backend's channel (for the log). */
  readonly endpoint: string;
  /** Opens a connection to the channel; fails when nothing listens. */
  connect(): Promise<MessageTransport>;
}

export interface RunningHelper<T> extends Disposable {
  readonly helper: IdeHelper<T>;
  readonly connector: Connector;
}

/** Starts the helper and keeps it attached to the backend until disposed. */
export function startIdeHelper<T extends TerminalHandle>(options: StartOptions<T>): RunningHelper<T> {
  const helper = createIdeHelper(options);
  const connector = startConnector({
    endpoint: options.endpoint,
    connect: options.connect,
    clock: options.clock,
    logger: options.logger,
    helper,
  });
  return {
    helper,
    connector,
    dispose(): void {
      connector.dispose();
      helper.dispose();
    },
  };
}
