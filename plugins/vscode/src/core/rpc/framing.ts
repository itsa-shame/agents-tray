const NEWLINE = 0x0a;
const CARRIAGE_RETURN = 0x0d;

/** A line longer than the channel allows: the connection ends. */
export class LineTooLongError extends Error {
  constructor(maxBytes: number) {
    super(`A line is longer than ${maxBytes} bytes.`);
    this.name = 'LineTooLongError';
  }
}

/**
 * Splits the bytes read from the channel into lines: `\n` ends a line and a `\r` before it is dropped; each whole line
 * is decoded as UTF-8, so a character split across reads stays whole. Empty lines are skipped.
 */
export class LineDecoder {
  private pending: Buffer = Buffer.alloc(0);

  constructor(private readonly maxLineBytes: number) {}

  /** The lines completed by `chunk`. Throws LineTooLongError when a line grows past the limit. */
  push(chunk: Uint8Array): readonly string[] {
    const data = this.pending.length === 0 ? Buffer.from(chunk) : Buffer.concat([this.pending, chunk]);
    const lines: string[] = [];
    let start = 0;
    for (let end = data.indexOf(NEWLINE, start); end !== -1; end = data.indexOf(NEWLINE, start)) {
      const stop = end > start && data[end - 1] === CARRIAGE_RETURN ? end - 1 : end;
      if (stop - start > this.maxLineBytes) throw new LineTooLongError(this.maxLineBytes);
      if (stop > start) lines.push(data.toString('utf8', start, stop));
      start = end + 1;
    }
    this.pending = Buffer.from(data.subarray(start));
    if (this.pending.length > this.maxLineBytes) throw new LineTooLongError(this.maxLineBytes);
    return lines;
  }
}

/** A message as one line of the channel. */
export function encodeLine(message: object): string {
  return `${JSON.stringify(message)}\n`;
}
