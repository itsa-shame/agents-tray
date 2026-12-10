import { describeError } from '../errors';
import { Logger } from '../types';

/**
 * Closes the window, once at a time: a second call while the close command runs does nothing. When the command
 * returns and the window is still here (the user kept it at the unsaved-files question), a later call tries again.
 */
export function createWindowCloser(closeWindow: () => PromiseLike<unknown>, logger: Logger): () => void {
  let closing = false;
  return () => {
    if (closing) return;
    closing = true;
    closeWindow().then(
      () => {
        closing = false;
      },
      (error: unknown) => {
        closing = false;
        logger.error(`The window did not close: ${describeError(error)}`);
      },
    );
  };
}
