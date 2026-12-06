import * as path from 'node:path';
import type { FullConfig, Reporter, Suite, TestCase } from '@playwright/test/reporter';
import { HARNESS_TAG } from '../helpers/cases';
import { CASE_ID, CURRENT_PLAN, PLAN_OSES, planCases, type PlanCase, type PlanOs, type Priority } from '../helpers/plan-catalog';

const PRIORITIES: readonly Priority[] = ['P1', 'P2', 'P3'];

/** Where a case is checked: the tests that carry its tag, and whether this OS skips them all. */
interface Coverage {
  readonly tests: string[];
  skippedHere: boolean;
}

/**
 * Which cases of a manual plan the specs check, from the tests' case tags (helpers/cases.ts): per area file and
 * priority, the P1 cases left manual, the tagged cases this plan lacks, and the tests that name no case. Run it with
 * the test list, which builds and starts nothing:
 *
 *   pnpm cases                     (playwright test --list --reporter=./reporters/cases-coverage.ts)
 *   E2E_PLAN=linux pnpm cases      against another OS's plan
 *
 * A test skipped on this OS by `test.skip(condition)` counts, marked "skipped here"; a `test.fixme` inside a test's
 * body only shows when it runs.
 */
class CasesCoverageReporter implements Reporter {
  private readonly plan: PlanOs = readPlan();

  printsToStdio(): boolean {
    return true;
  }

  onBegin(config: FullConfig, suite: Suite): void {
    const cases = planCases(this.plan);
    const coverage = new Map<string, Coverage>();
    const nameless: string[] = [];
    for (const test of suite.allTests()) {
      const ids = test.tags.map((tag) => tag.slice(1)).filter((tag) => CASE_ID.test(tag));
      if (ids.length === 0 && !test.tags.includes(HARNESS_TAG)) nameless.push(describe(config, test));
      for (const id of ids) {
        const entry = coverage.get(id) ?? { tests: [], skippedHere: true };
        entry.tests.push(describe(config, test));
        entry.skippedHere &&= test.expectedStatus === 'skipped';
        coverage.set(id, entry);
      }
    }

    const lines = [
      `Cases of docs/testing/${this.plan} the specs check (${suite.allTests().length} tests):`,
      '',
      ...areaTable([...cases.values()], coverage),
      '',
      ...section('P1 cases left manual', [...cases.values()]
        .filter((planCase) => planCase.priority === 'P1' && !coverage.has(planCase.id))
        .map((planCase) => `${planCase.id} · ${planCase.title}`)),
      ...section('Checked, but skipped on this OS', [...coverage.entries()]
        .filter(([id, entry]) => entry.skippedHere && cases.has(id)).map(([id]) => id)),
      ...section(`Tagged, but not in the ${this.plan} plan`, [...coverage.keys()].filter((id) => !cases.has(id))),
      ...section('Tests that name no case (and are not @harness)', nameless),
    ];
    console.log(lines.join('\n'));
  }
}

function readPlan(): PlanOs {
  const asked = process.env.E2E_PLAN;
  if (!asked) return CURRENT_PLAN;
  if (!PLAN_OSES.includes(asked as PlanOs)) throw new Error(`E2E_PLAN must be one of ${PLAN_OSES.join(', ')}.`);
  return asked as PlanOs;
}

/** One row per area file: automated / all per priority. */
function areaTable(cases: readonly PlanCase[], coverage: ReadonlyMap<string, Coverage>): string[] {
  const areas = [...new Set(cases.map((planCase) => planCase.area))];
  const count = (selected: readonly PlanCase[]): string =>
    `${selected.filter((planCase) => coverage.has(planCase.id)).length}/${selected.length}`;
  const row = (label: string, selected: readonly PlanCase[]): string =>
    [label.padEnd(28), ...PRIORITIES.map((priority) =>
      count(selected.filter((planCase) => planCase.priority === priority)).padStart(8)), count(selected).padStart(9)]
      .join('');
  return [
    ['Area'.padEnd(28), ...PRIORITIES.map((priority) => priority.padStart(8)), 'All'.padStart(9)].join(''),
    ...areas.map((area) => row(area, cases.filter((planCase) => planCase.area === area))),
    row('Total', cases),
  ];
}

function section(title: string, items: readonly string[]): string[] {
  return items.length === 0 ? [] : [`${title} (${items.length}):`, ...items.map((item) => `  ${item}`), ''];
}

function describe(config: FullConfig, test: TestCase): string {
  const file = path.relative(config.rootDir, test.location.file).split(path.sep).join('/');
  return `${file}:${test.location.line} ${test.title}`;
}

export default CasesCoverageReporter;
