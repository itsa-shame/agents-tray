export function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

export interface EventuallyOptions {
  readonly timeoutMs?: number;
  readonly intervalMs?: number;
  /** The error's text once the time is up (asked for only then: it may read the latest state). */
  readonly message?: () => string | Promise<string>;
}

const DEFAULT_TIMEOUT_MS = 10_000;
const DEFAULT_INTERVAL_MS = 100;

/**
 * Asks `read` again and again until it gives something other than undefined, and returns that; throws once the time is
 * up. For state outside Playwright's reach (the engine, the hub, files), where `expect.poll` would hide the value.
 */
export async function eventually<T>(read: () => T | undefined | Promise<T | undefined>,
  options: EventuallyOptions = {}): Promise<T> {
  const timeoutMs = options.timeoutMs ?? DEFAULT_TIMEOUT_MS;
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const value = await read();
    if (value !== undefined) return value;
    if (Date.now() > deadline) {
      throw new Error(options.message ? await options.message() : `Nothing came within ${timeoutMs} ms.`);
    }
    await sleep(options.intervalMs ?? DEFAULT_INTERVAL_MS);
  }
}
