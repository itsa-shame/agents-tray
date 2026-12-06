/**
 * What the emulated backends report, settable by a test before or during it: the subscription limits Claude's and
 * Codex's backends send with each reply, the plan and quota Google's Code Assist service reports for agy, and the
 * versions each agent's release channels publish (its own installer, npm, WinGet, the feeds of the versions page).
 */
export interface Backends {
  claude: {
    /** Utilization 0–1 and reset (unix seconds) of the 5-hour and 7-day windows. */
    fiveHour: { utilization: number; resetsAt: number };
    sevenDay: { utilization: number; resetsAt: number };
    /** What `downloads.claude.ai/claude-code-releases/latest` answers, and npm's `latest` tag. */
    latestVersion: string;
    /** What `…/claude-code-releases/stable` answers, and npm's `stable` tag. */
    stableVersion: string;
    /** Every version published (the latest and stable ones are added when missing). */
    versions: string[];
  };
  codex: {
    /** Percent used, window length (minutes) and reset (unix seconds) of the primary and secondary windows. */
    primary: { usedPercent: number; windowMinutes: number; resetsAt: number };
    secondary: { usedPercent: number; windowMinutes: number; resetsAt: number };
    planType: string;
    latestVersion: string;
    versions: string[];
  };
  agy: {
    tier: string;
    /** Per model: the fraction left (0–1) and when it resets. */
    quota: Array<{ modelId: string; remainingFraction: number; resetTime: string }>;
    /** The build the updater's manifest names. */
    latestVersion: string;
    /** The builds winget-pkgs lists. */
    versions: string[];
  };
}

export function defaultBackends(now = Date.now()): Backends {
  const seconds = Math.floor(now / 1000);
  return {
    claude: {
      fiveHour: { utilization: 0.25, resetsAt: seconds + 3 * 3600 },
      sevenDay: { utilization: 0.1, resetsAt: seconds + 5 * 86_400 },
      latestVersion: '2.1.0',
      stableVersion: '2.0.8',
      versions: ['2.1.0', '2.0.8', '2.0.5'],
    },
    codex: {
      primary: { usedPercent: 25, windowMinutes: 300, resetsAt: seconds + 3 * 3600 },
      secondary: { usedPercent: 10, windowMinutes: 10_080, resetsAt: seconds + 5 * 86_400 },
      planType: 'plus',
      latestVersion: '0.172.0',
      versions: ['0.172.0', '0.171.0', '0.170.0'],
    },
    agy: {
      tier: 'standard-tier',
      quota: [{ modelId: 'gemini-3-pro', remainingFraction: 0.8, resetTime: new Date(now + 4 * 3600_000).toISOString() }],
      latestVersion: '1.5.18',
      versions: ['1.5.18', '1.5.12', '1.4.9'],
    },
  };
}

/** An agent's published versions, newest first, with its channels' versions in them. */
export function publishedVersions(channel: { latestVersion: string; stableVersion?: string; versions: string[] }): string[] {
  const all = new Set([channel.latestVersion, ...(channel.stableVersion ? [channel.stableVersion] : []), ...channel.versions]);
  return [...all].sort(compareVersionsDescending);
}

export function compareVersionsDescending(a: string, b: string): number {
  const left = a.split('.').map(Number);
  const right = b.split('.').map(Number);
  for (let i = 0; i < Math.max(left.length, right.length); i++) {
    const difference = (right[i] ?? 0) - (left[i] ?? 0);
    if (difference !== 0) return difference;
  }
  return 0;
}
