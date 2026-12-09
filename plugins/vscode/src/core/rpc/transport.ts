import { Disposable } from '../types';

/**
 * One connection carrying lines: Node's socket (a named pipe or a Unix socket) in the extension, an in-memory pair in
 * tests.
 */
export interface MessageTransport {
  /** Writes one line (it ends in `\n`); settles once it was handed to the system, fails when the connection is gone. */
  send(line: string): Promise<void>;
  /** Each complete line read, without its line end. */
  onLine(listener: (line: string) => void): Disposable;
  /** The connection ended (either side, or an error); fires once. */
  onClose(listener: (error?: Error) => void): Disposable;
  close(): void;
}
