/** A caught value as a line of text for the log or a message. */
export function describeError(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}
