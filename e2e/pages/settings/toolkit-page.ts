import type { AppWindow, ElementProps, Locator } from '../../services/engine/locator';
import { byTop } from './settings-window';
import { Sheet } from './sheet';

/** A merge's preview reads every connected folder; a pass waits two quiet seconds after a change. */
const SLOW_MS = 30_000;

/** A variant of a conflict as the sheet shows it: its id in the choice and its label ("From Main (Claude)"). */
export interface ToolkitVariant {
  readonly id: string;
  readonly label: string;
}

/** A change of the history as a list shows it: its record's id and what made it ("First merge"). */
export interface ToolkitChangeRow {
  readonly id: string;
  readonly text: string;
}

/**
 * Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md): the switch (`isChecked`; ticking it opens the first
 * merge's sheet), the counts per kind and the last pass while it is on, every subscription's own box
 * (`toolkit-subscription:<machine>/<subscription>`), the open conflicts with Resolve…; and the merge's sheet
 * (`toolkit-merge`): Conflicts with a radio button per variant, Changes as text, then the action under `sheet-next`.
 */
export class ToolkitPage {
  readonly enable: Locator;
  readonly error: Locator;
  readonly counts: Locator;
  readonly lastPass: Locator;
  readonly conflicts: Locator;
  readonly conflictsList: Locator;
  readonly resolve: Locator;
  /** The sheet's lines. */
  readonly changes: Locator;
  readonly noConflicts: Locator;
  readonly noChanges: Locator;
  readonly sheetError: Locator;
  readonly sheet: Sheet;
  /** The page's History part (docs/toolkit-history/PLAN.md): its empty line, All changes… and Clear history…. */
  readonly history: Locator;
  readonly historyEmpty: Locator;
  readonly historyAll: Locator;
  readonly historyClear: Locator;
  /** The history's sheet: its action (Undo this change), Restore this version, Only this entry, All entries. */
  readonly undo: Locator;
  readonly undoText: Locator;
  readonly restore: Locator;
  readonly narrow: Locator;
  readonly widen: Locator;
  readonly filter: Locator;
  readonly historyNote: Locator;
  readonly historyError: Locator;
  /** The Clear history sheet's action. */
  readonly clearHistory: Locator;

  constructor(private readonly window: AppWindow) {
    this.enable = window.byId('toolkit-enable');
    this.error = window.byId('toolkit-error');
    this.counts = window.byId('toolkit-counts');
    this.lastPass = window.byId('toolkit-last-pass');
    this.conflicts = window.byId('toolkit-conflicts');
    this.conflictsList = window.byId('toolkit-conflicts-list');
    this.resolve = window.byId('toolkit-resolve');
    this.changes = window.byId('toolkit-merge-changes');
    this.noConflicts = window.byId('toolkit-merge-no-conflicts');
    this.noChanges = window.byId('toolkit-merge-no-changes');
    this.sheetError = window.byId('toolkit-merge-error');
    this.sheet = new Sheet(window);
    this.history = window.byId('toolkit-history');
    this.historyEmpty = window.byId('toolkit-history-empty');
    this.historyAll = window.byId('toolkit-history-all');
    this.historyClear = window.byId('toolkit-history-clear');
    this.undo = window.byId('toolkit-undo');
    this.undoText = window.byId('toolkit-undo-text');
    this.restore = window.byId('toolkit-restore');
    this.narrow = window.byId('toolkit-history-narrow');
    this.widen = window.byId('toolkit-history-widen');
    this.filter = window.byId('toolkit-history-filter');
    this.historyNote = window.byId('toolkit-history-note');
    this.historyError = window.byId('toolkit-history-error');
    this.clearHistory = window.byId('toolkit-clear-history');
  }

  /**
   * The changes listed, top to bottom: on the page (`toolkit-history-row:<id>`) or in the history's sheet
   * (`toolkit-change:<id>`), each with its record's id and its words (when, what made it, the entries).
   */
  async historyRows(where: 'page' | 'sheet'): Promise<ToolkitChangeRow[]> {
    const prefix = where === 'page' ? 'toolkit-history-row:' : 'toolkit-change:';
    const rows: ElementProps[] = await this.window.byId(`${prefix}*`).queryAll();
    // A row's texts in visual order: when, what made it and from where, the entries.
    return byTop(rows.filter((row) => row.visible))
      .map((row) => ({ id: (row.id ?? '').slice(prefix.length), text: row.texts?.[1] ?? '' }));
  }

  /** A change in the history's sheet, by its record's id. */
  change(id: string): Locator {
    return this.window.byId(`toolkit-change:${id}`);
  }

  /** An entry of the change open in the sheet (`skills/review`). */
  entry(key: string): Locator {
    return this.window.byId(`toolkit-change-entry:${key}`);
  }

  /** The chosen entry's diff, a line each in order: headings, `+ ` and `− ` lines, notes. */
  async diff(): Promise<string[]> {
    const prefix = 'toolkit-diff-line:';
    const lines: ElementProps[] = await this.window.byId(`${prefix}*`).queryAll();
    return lines.filter((line) => line.visible)
      .map((line) => ({ index: Number((line.id ?? '').slice(prefix.length)), text: line.text ?? '' }))
      .sort((a, b) => a.index - b.index)
      .map((line) => line.text);
  }

  /** Waits until the list shows this many changes, the newest first; then returns them. */
  async waitHistory(where: 'page' | 'sheet', count: number): Promise<ToolkitChangeRow[]> {
    const deadline = Date.now() + SLOW_MS;
    for (;;) {
      const rows = await this.historyRows(where);
      if (rows.length === count) return rows;
      if (Date.now() > deadline) throw new Error(`The ${where} lists ${rows.length} changes, not ${count}.`);
      await new Promise((resolve) => setTimeout(resolve, 300));
    }
  }

  /** Waits until the diff has a line that equals the text. */
  async waitDiffLine(text: string): Promise<string[]> {
    const deadline = Date.now() + SLOW_MS;
    for (;;) {
      const lines = await this.diff();
      if (lines.includes(text)) return lines;
      if (Date.now() > deadline) throw new Error(`No diff line reads '${text}': ${JSON.stringify(lines)}`);
      await new Promise((resolve) => setTimeout(resolve, 300));
    }
  }

  /** A subscription's box: `local` for this computer's, a server's id otherwise. */
  subscription(id: string, machine = 'local'): Locator {
    return this.window.byId(`toolkit-subscription:${machine}/${id}`);
  }

  /** A conflict in the sheet, by its id (`skills/review`, `removed:local/work`). */
  conflict(id: string): Locator {
    return this.window.byId(`toolkit-conflict:${id}`);
  }

  /** A conflict's variants, top to bottom as shown (the engine lists them in no set order). */
  async variants(conflictId: string): Promise<ToolkitVariant[]> {
    const prefix = `toolkit-variant:${conflictId}:`;
    const rows: ElementProps[] = await this.window.byId(`${prefix}*`).queryAll();
    return byTop(rows.filter((row) => row.visible)).map((row) => ({ id: (row.id ?? '').slice(prefix.length), label: row.text ?? '' }));
  }

  /** Chooses the variant whose label contains the words. */
  async choose(conflictId: string, label: string): Promise<void> {
    const variant = (await this.variants(conflictId)).find((row) => row.label.includes(label));
    if (!variant) throw new Error(`No variant of ${conflictId} reads '${label}'.`);
    await this.window.byId(`toolkit-variant:${conflictId}:${variant.id}`).click();
  }

  /** The sheet's action (Next, then Turn on / Connect / Apply), waiting until it can be pressed. */
  async next(): Promise<void> {
    await this.sheet.next.waitFor({ state: 'enabled', timeoutMs: SLOW_MS });
    await this.sheet.next.click();
  }

  /**
   * Runs a merge's sheet to its end: a variant for each conflict by the words of its label, Next to Changes, then the
   * action. Ticking the switch (the first merge) or a subscription's box (a join) opens the sheet first.
   */
  async merge(open: Locator, choices: Readonly<Record<string, string>> = {}): Promise<void> {
    await open.click();
    await this.sheet.waitOpen('toolkit-merge');
    for (const [conflict, label] of Object.entries(choices)) {
      await this.conflict(conflict).waitFor({ state: 'visible', timeoutMs: SLOW_MS });
      await this.choose(conflict, label);
    }
    await this.next();
    await this.sheet.step('Changes').waitFor({ match: { 'model.IsCurrent': true }, timeoutMs: SLOW_MS });
    await this.next();
    await this.sheet.waitClosed('toolkit-merge');
  }

  /** The first merge with these choices; the switch is ticked after it. */
  async turnOn(choices: Readonly<Record<string, string>> = {}): Promise<void> {
    await this.merge(this.enable, choices);
    await this.enable.waitFor({ match: { isChecked: true } });
  }
}
