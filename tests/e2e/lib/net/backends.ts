/**
 * What the emulated backends report, settable by a test before or during it: the subscription limits Claude's and
 * Codex's backends send with each reply, and the plan and quota Google's Code Assist service reports for agy.
 */
export interface Backends {
  claude: {
    /** Utilization 0–1 and reset (unix seconds) of the 5-hour and 7-day windows. */
    fiveHour: { utilization: number; resetsAt: number };
    sevenDay: { utilization: number; resetsAt: number };
    /** What `downloads.claude.ai/claude-code-releases/stable` (and `latest`) answers. */
    latestVersion: string;
  };
  codex: {
    /** Percent used, window length (minutes) and reset (unix seconds) of the primary and secondary windows. */
    primary: { usedPercent: number; windowMinutes: number; resetsAt: number };
    secondary: { usedPercent: number; windowMinutes: number; resetsAt: number };
    planType: string;
    latestVersion: string;
  };
  agy: {
    tier: string;
    /** Per model: the fraction left (0–1) and when it resets. */
    quota: Array<{ modelId: string; remainingFraction: number; resetTime: string }>;
    latestVersion: string;
  };
}

export function defaultBackends(now = Date.now()): Backends {
  const seconds = Math.floor(now / 1000);
  return {
    claude: {
      fiveHour: { utilization: 0.25, resetsAt: seconds + 3 * 3600 },
      sevenDay: { utilization: 0.1, resetsAt: seconds + 5 * 86_400 },
      latestVersion: '2.1.0',
    },
    codex: {
      primary: { usedPercent: 25, windowMinutes: 300, resetsAt: seconds + 3 * 3600 },
      secondary: { usedPercent: 10, windowMinutes: 10_080, resetsAt: seconds + 5 * 86_400 },
      planType: 'plus',
      latestVersion: '0.172.0',
    },
    agy: {
      tier: 'standard-tier',
      quota: [{ modelId: 'gemini-3-pro', remainingFraction: 0.8, resetTime: new Date(now + 4 * 3600_000).toISOString() }],
      latestVersion: '1.5.18',
    },
  };
}
