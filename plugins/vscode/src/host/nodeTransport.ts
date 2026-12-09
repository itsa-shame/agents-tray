import * as net from 'net';
import { MAX_LINE_BYTES } from '../core/constants';
import { LineDecoder } from '../core/rpc/framing';
import { MessageTransport } from '../core/rpc/transport';
import { Disposable } from '../core/types';

function listenerSet<A extends unknown[]>() {
  let listeners: readonly ((...args: A) => void)[] = [];
  return {
    add(listener: (...args: A) => void): Disposable {
      listeners = [...listeners, listener];
      return { dispose: () => (listeners = listeners.filter((known) => known !== listener)) };
    },
    fire(...args: A): void {
      [...listeners].forEach((listener) => listener(...args));
    },
  };
}

/** A connected socket as a line transport: UTF-8 lines in both directions, `\n` framing, the channel's line limit. */
export function socketTransport(socket: net.Socket, maxLineBytes: number = MAX_LINE_BYTES): MessageTransport {
  const decoder = new LineDecoder(maxLineBytes);
  const lines = listenerSet<[string]>();
  const closes = listenerSet<[Error | undefined]>();
  let closed = false;
  let lastError: Error | undefined;

  socket.on('data', (chunk: Buffer) => {
    let complete: readonly string[];
    try {
      complete = decoder.push(chunk);
    } catch (error) {
      socket.destroy(error instanceof Error ? error : new Error(String(error)));
      return;
    }
    complete.forEach((line) => lines.fire(line));
  });
  socket.on('error', (error) => {
    lastError = error;
  });
  socket.on('close', () => {
    if (closed) return;
    closed = true;
    closes.fire(lastError);
  });

  return {
    send: (line) =>
      new Promise((resolve, reject) => {
        if (closed || socket.destroyed) {
          reject(new Error('The connection is closed.'));
          return;
        }
        socket.write(line, 'utf8', (error) => (error ? reject(error) : resolve()));
      }),
    onLine: (listener) => lines.add(listener),
    onClose: (listener) => closes.add(listener),
    close: () => socket.destroy(),
  };
}

/** Connects to the backend's channel (a named pipe or a Unix socket); fails when nothing listens there. */
export function connectNode(endpoint: string): Promise<MessageTransport> {
  return new Promise((resolve, reject) => {
    const socket = net.createConnection(endpoint);
    const failed = (error: Error): void => {
      socket.destroy();
      reject(error);
    };
    socket.once('error', failed);
    socket.once('connect', () => {
      socket.off('error', failed);
      resolve(socketTransport(socket));
    });
  });
}
