import type { ToolName } from '../sandbox/tools';

/** The agents the harness can put into a sandbox. */
export type AgentName = 'claude' | 'codex' | 'agy';

/**
 * How an agent gets installed: its own installer (the default), npm (the real one, with the hub as its registry), or
 * WinGet (the sandbox emulator's, from the hub's copy of WinGet's source).
 */
export type InstallVia = 'own' | 'npm' | 'winget';

export interface AgentInstallSpec {
  readonly agent: AgentName;
  readonly via?: InstallVia;
  /** The version to install; the channel's latest when left out. */
  readonly version?: string;
}

/**
 * An agent as a test names it: `claude` (its own installer, the latest version), `codex:npm`, `agy:winget`,
 * `claude@2.0.8`, `codex:npm@0.171.0` — a string, because Playwright reads an option array whose second item is an
 * object as a [value, options] pair.
 */
export type AgentSpec = AgentName | `${AgentName}:${InstallVia}` | `${AgentName}@${string}` |
  `${AgentName}:${InstallVia}@${string}` | AgentInstallSpec;

/** Each agent's package on npm (the Antigravity CLI has none) and on WinGet. */
export const PACKAGES: Readonly<Record<AgentName, { npm?: string; winget: string }>> = {
  claude: { npm: '@anthropic-ai/claude-code', winget: 'Anthropic.ClaudeCode' },
  codex: { npm: '@openai/codex', winget: 'OpenAI.Codex' },
  agy: { winget: 'Google.AntigravityCLI' },
};

const SPEC = /^(claude|codex|agy)(?::(own|npm|winget))?(?:@(.+))?$/;

export function normalise(spec: AgentSpec): Required<Pick<AgentInstallSpec, 'agent' | 'via'>> & AgentInstallSpec {
  if (typeof spec !== 'string') return { ...spec, via: spec.via ?? 'own' };

  const match = SPEC.exec(spec);
  if (!match) throw new Error(`Not an agent spec: ${spec} (agent[:own|npm|winget][@version]).`);
  return { agent: match[1] as AgentName, via: (match[2] ?? 'own') as InstallVia, version: match[3] };
}

/** The package managers the specs install with. */
export function toolsFor(specs: readonly AgentSpec[]): ToolName[] {
  return [...new Set(specs.map(normalise).map((spec) => spec.via).filter((via): via is ToolName => via !== 'own'))];
}
