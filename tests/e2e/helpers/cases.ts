import type { TestDetails, TestDetailsAnnotation } from '@playwright/test';
import { CASE_ID, CURRENT_PLAN, findCase, type PlanCase, type Priority } from './plan-catalog';

/** The tag of a test that checks the harness itself (record mode) rather than a case of the plans. */
export const HARNESS_TAG = '@harness';

/** The annotation type each case of a test is listed under in the report. */
export const CASE_ANNOTATION = 'case';

const PRIORITIES: readonly Priority[] = ['P1', 'P2', 'P3'];

/**
 * A test's details from the manual plans' cases it checks (docs/testing/<os>/): a tag per case (`@SES-09`) and per
 * priority among them (`@P1`), and an annotation per case with its title, priority, effects and plan file. So
 * `--grep @P1` runs the tests of the smoke cases, `--grep "@P1|@P2"` a regression, `--grep @SES-09` one case.
 *
 * The first id is the case the test is about; the others are checked along the way. Ids are looked up in this OS's
 * plan first, then in the others (a case of one OS only, its test skipped elsewhere); an id no plan has fails the
 * loading of the spec file, so a renumbered case cannot go unnoticed.
 */
export function cases(...ids: string[]): TestDetails {
  if (ids.length === 0) throw new Error('cases() needs at least one case id.');

  const found = ids.map(lookUp);
  const priorities = PRIORITIES.filter((priority) => found.some((planCase) => planCase.priority === priority));
  return {
    tag: [...found.map((planCase) => `@${planCase.id}`), ...priorities.map((priority) => `@${priority}`)],
    annotation: found.map(annotation),
  };
}

/** A test of the harness itself: tagged `@harness`, no plan case. */
export function harness(description: string): TestDetails {
  return { tag: [HARNESS_TAG], annotation: [{ type: 'harness', description }] };
}

function lookUp(id: string): PlanCase {
  if (!CASE_ID.test(id)) throw new Error(`'${id}' is not a case id (an area prefix and a number: SES-09).`);
  const found = findCase(id);
  if (!found) throw new Error(`${id} is in no plan of docs/testing: renumbered or removed?`);
  return found;
}

function annotation(planCase: PlanCase): TestDetailsAnnotation {
  const effects = planCase.effects.length > 0 ? ` · ${planCase.effects.join(' ')}` : '';
  const elsewhere = planCase.file.includes(`/${CURRENT_PLAN}/`) ? '' : ` (not in the ${CURRENT_PLAN} plan)`;
  return {
    type: CASE_ANNOTATION,
    description: `${planCase.id} · ${planCase.title} — ${planCase.priority}${effects} — ${planCase.file}${elsewhere}`,
  };
}
