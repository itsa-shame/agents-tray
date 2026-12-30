import { ATTACH_ERROR_RETRY_MS, ATTACH_TIMEOUT_MS, Methods, PROTOCOL_VERSION, RECONNECT_DELAY_MS } from '../constants';
import { describeError } from '../errors';
import { RpcPeer } from '../rpc/peer';
import { INVALID_ARGUMENT_KIND, RpcError } from '../rpc/rpcError';
import { MessageTransport } from '../rpc/transport';
import { Clock, Disposable, Logger } from '../types';
import { IdeHelper } from './helper';

/** Where the connector is: trying to reach the backend, attached to it, refused by it, or stopped. */
export type ConnectorState = 'connecting' | 'attached' | 'refused' | 'stopped';

export interface ConnectorOptions {
  /** The channel, for the log. */
  readonly endpoint: string;
  connect(): Promise<MessageTransport>;
  readonly clock: Clock;
  readonly logger: Logger;
  readonly helper: Pick<IdeHelper<unknown>, 'configure' | 'attachParams' | 'attached'>;
}

export interface Connector extends Disposable {
  readonly state: ConnectorState;
}

function describeWelcome(welcome: unknown): string {
  if (typeof welcome !== 'object' || welcome === null) return '';
  const { pid, build } = welcome as { pid?: unknown; build?: unknown };
  return ` (pid ${String(pid)}, build ${String(build)})`;
}

/**
 * Keeps this window attached to the backend: connects, says `ide.attach`, and when there is no backend or the connection
 * ends, tries again every 2 s (logged once per outage, not every try). A backend that refuses the protocol
 * (`invalidArgument`) is logged once and not tried again until the extension restarts; another error answer to the
 * attach (an older backend) is tried again after 30 s.
 */
export function startConnector(options: ConnectorOptions): Connector {
  const { clock, logger, helper } = options;
  let state: ConnectorState = 'connecting';
  let stopped = false;
  let quiet = false;
  let peer: RpcPeer | undefined;
  let wake: (() => void) | undefined;

  const wait = (ms: number): Promise<void> =>
    new Promise((resolve) => {
      const timer = clock.setTimeout(() => {
        wake = undefined;
        resolve();
      }, ms);
      wake = () => {
        timer.dispose();
        wake = undefined;
        resolve();
      };
    });

  const outage = (message: string): void => {
    if (!quiet) logger.info(`${message}; trying again every ${RECONNECT_DELAY_MS / 1000} s.`);
    quiet = true;
  };

  /** One connection from connect to its end; returns the delay before the next one, or undefined to stop. */
  const session = async (): Promise<number | undefined> => {
    let transport: MessageTransport;
    try {
      transport = await options.connect();
    } catch (error) {
      outage(`No Agents Toolkit backend at ${options.endpoint} (${describeError(error)})`);
      return RECONNECT_DELAY_MS;
    }
    if (stopped) {
      transport.close();
      return undefined;
    }

    const current = new RpcPeer(transport, clock, logger);
    peer = current;
    const ended = new Promise<void>((resolve) => current.onClose(() => resolve()));
    helper.configure(current);
    const sent = helper.attachParams();
    try {
      const welcome = await current.request(Methods.attach, sent, ATTACH_TIMEOUT_MS);
      logger.info(`Attached to the Agents Toolkit backend${describeWelcome(welcome)}.`);
      quiet = false;
      state = 'attached';
      helper.attached(current, sent);
      await ended;
      helper.attached(undefined);
      state = 'connecting';
      if (!stopped) outage('The connection to the Agents Toolkit backend ended');
      return RECONNECT_DELAY_MS;
    } catch (error) {
      current.close();
      if (error instanceof RpcError && error.kind === INVALID_ARGUMENT_KIND) {
        logger.error(`The backend refused protocol ${PROTOCOL_VERSION} (${error.message}); `
          + 'this window tries again only after VS Code restarts. Update Agents Toolkit or this extension.');
        state = 'refused';
        return undefined;
      }
      if (error instanceof RpcError) {
        logger.warn(`The backend did not accept ide.attach (${error.message}); trying again in ${ATTACH_ERROR_RETRY_MS / 1000} s.`);
        return ATTACH_ERROR_RETRY_MS;
      }
      outage(`ide.attach was not answered (${describeError(error)})`);
      return RECONNECT_DELAY_MS;
    } finally {
      if (peer === current) peer = undefined;
    }
  };

  const run = async (): Promise<void> => {
    while (!stopped) {
      const delay = await session();
      if (delay === undefined || stopped) break;
      await wait(delay);
    }
    if (state !== 'refused') state = 'stopped';
  };
  run().catch((error: unknown) => {
    state = 'stopped';
    logger.error(`The connection to the backend stopped: ${describeError(error)}`);
  });

  return {
    get state(): ConnectorState {
      return state;
    },
    dispose(): void {
      stopped = true;
      wake?.();
      peer?.close();
    },
  };
}
