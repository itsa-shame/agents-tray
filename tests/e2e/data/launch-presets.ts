import type { AgentChoice } from '../pages/settings/installations-page';

/** A ready-made launch configuration: its name and the flags it adds (empty for one that sets only variables). */
export type Preset = readonly [name: string, args: string];

/** The ready-made configurations of each agent, in the table's order after "No configuration" (LaunchPresets). */
export const LAUNCH_PRESETS: Readonly<Record<AgentChoice, readonly Preset[]>> = {
  Claude: [
    ['Plan', '--permission-mode plan'], ['Accept edits', '--permission-mode acceptEdits'], ['Auto', '--permission-mode auto'],
    ['Remote Control', '--remote-control'], ['Opus, max effort', '--model opus --effort max'], ['Worktree', '--worktree'],
    ['Safe mode', '--safe-mode'], ['Debug', '--verbose --debug'],
    ['Skip permissions (sandbox)', '--dangerously-skip-permissions'],
  ],
  Codex: [
    ['Read-only', '--sandbox read-only --ask-for-approval on-request'], ['Workspace write', ''], ['Auto review', ''],
    ['Web search', '--search'], ['Keep scrollback', '--no-alt-screen'],
    ['Full access (sandboxed machine)', '--dangerously-bypass-approvals-and-sandbox'],
  ],
  Antigravity: [
    ['Plan', '--mode plan'], ['Accept edits', '--mode accept-edits'], ['Auto', '--mode auto'], ['Sandbox', '--sandbox'],
    ['Remote Control', '--remote-control'], ['Max effort', '--effort max'],
    ['Skip permissions', '--dangerously-skip-permissions'],
  ],
};
