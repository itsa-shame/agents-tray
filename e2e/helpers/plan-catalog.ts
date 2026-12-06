import * as fs from 'node:fs';
import * as path from 'node:path';
import { isMac, isWindows, repoRoot } from './paths';

/** The manual plans, one per OS (docs/testing/<os>/). */
export type PlanOs = 'windows' | 'linux' | 'macos';

export const PLAN_OSES: readonly PlanOs[] = ['windows', 'linux', 'macos'];

/** The plan of the OS the tests run on. */
export const CURRENT_PLAN: PlanOs = isWindows ? 'windows' : isMac ? 'macos' : 'linux';

export type Priority = 'P1' | 'P2' | 'P3';

/** A case of a manual plan: `### SES-09 · An Antigravity session` and its line `` `P1` · `agent` ``. */
export interface PlanCase {
  readonly id: string;
  readonly title: string;
  readonly priority: Priority;
  /** The effect tags (`safe`, `config`, `agent`, `net`, `system`, `account`). */
  readonly effects: readonly string[];
  /** The plan's file, relative to the repository (`docs/testing/windows/05-sessions.md`). */
  readonly file: string;
  /** The area file's name without `.md` (`05-sessions`). */
  readonly area: string;
}

/** A case id as the plans write it: an area prefix and a number (`SES-09`, `HIS-01`). */
export const CASE_ID = /^[A-Z]+-\d{2,}$/;

const PLANS_DIR = path.join(repoRoot, 'docs', 'testing');
const AREA_FILE = /^\d{2}-[a-z-]+\.md$/;
const HEADING = /^### ([A-Z]+-\d{2,}) · (.+)$/;
const META = /^`(P[123])`(.*)$/;

const catalogs = new Map<PlanOs, ReadonlyMap<string, PlanCase>>();

/** Every case of an OS's plan by id, read once per process from docs/testing/<os>/NN-*.md. */
export function planCases(os: PlanOs = CURRENT_PLAN): ReadonlyMap<string, PlanCase> {
  const known = catalogs.get(os);
  if (known) return known;

  const folder = path.join(PLANS_DIR, os);
  const cases = new Map<string, PlanCase>();
  for (const name of fs.readdirSync(folder).filter((file) => AREA_FILE.test(file)).sort()) {
    for (const found of parseArea(path.join(folder, name))) {
      if (cases.has(found.id)) throw new Error(`${found.id} appears twice in docs/testing/${os}.`);
      cases.set(found.id, found);
    }
  }
  catalogs.set(os, cases);
  return cases;
}

/** The case in the current OS's plan, else in the first other plan that has it; undefined when no plan does. */
export function findCase(id: string): PlanCase | undefined {
  return planCases(CURRENT_PLAN).get(id) ?? PLAN_OSES.map((os) => planCases(os).get(id)).find(Boolean);
}

/** The cases of one area file, in order. A heading without its priority line is a mistake in the plan. */
function parseArea(file: string): PlanCase[] {
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/);
  const area = path.basename(file, '.md');
  const relative = path.relative(repoRoot, file).split(path.sep).join('/');
  const cases: PlanCase[] = [];
  lines.forEach((line, index) => {
    const heading = HEADING.exec(line);
    if (!heading) return;

    const meta = META.exec(lines[index + 1] ?? '');
    if (!meta) throw new Error(`${relative}:${index + 2}: ${heading[1]} has no priority line.`);
    const effects = [...meta[2].matchAll(/`([a-z]+)`/g)].map((match) => match[1]);
    cases.push({ id: heading[1], title: heading[2], priority: meta[1] as Priority, effects, file: relative, area });
  });
  return cases;
}
