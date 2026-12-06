import * as crypto from 'node:crypto';

/** A token shaped like one from `claude setup-token` (the app checks the prefix and the length only). */
export function setupToken(): string {
  return `sk-ant-oat01-${crypto.randomBytes(60).toString('base64url')}`;
}

/** A subscription window of Claude's status line: percent used, and seconds until it resets (negative: passed). */
export interface LimitWindow {
  readonly used: number;
  readonly resetsIn: number;
}

/** A neutral project folder as Claude reports it. */
const SITE = 'C:\\Users\\user\\site';

/** The state Claude Code pipes to its status-line command, with the 5-hour and weekly windows given. */
export function claudeStatusLine(fiveHour: LimitWindow, weekly: LimitWindow): string {
  const now = Math.floor(Date.now() / 1000);
  return JSON.stringify({
    session_id: crypto.randomUUID(),
    cwd: SITE,
    model: { id: 'claude-sonnet-4-5', display_name: 'Sonnet 4.5' },
    workspace: { current_dir: SITE, project_dir: SITE },
    rate_limits: {
      five_hour: { used_percentage: fiveHour.used, resets_at: now + fiveHour.resetsIn },
      seven_day: { used_percentage: weekly.used, resets_at: now + weekly.resetsIn },
    },
  });
}
