import type { AppWindow, Locator } from '../../services/engine/locator';

/** A conflict's or a diverged ref's row as the details bind it (ConflictRow). */
export interface ConflictModel {
  readonly id: string;
  readonly Key: string;
  readonly Name: string;
  readonly Text: string;
  readonly IsRef: boolean;
}

/**
 * The selected mapping's details under Settings › Machines' folders (FolderDetailsView; docs/remote-agents/ui.md): its
 * state and facts, Sync now, Open folder, the conflicts and diverged refs with Keep this computer's / Keep the
 * server's, the problems, how many own patterns it has with "Own patterns…", which opens them with Save and git's
 * rules in a sheet (docs/settings-sheets/PLAN.md).
 */
export class FolderDetails {
  readonly details: Locator;
  readonly state: Locator;
  readonly facts: Locator;
  /** When the files were last synchronized and from which side; where the client shows it (Windows, macOS). */
  readonly files: Locator;
  /** When branches and tags last moved and from which side, and the last check; where the client shows it. */
  readonly history: Locator;
  readonly exchange: Locator;
  readonly open: Locator;
  readonly conflictsTable: Locator;
  readonly problemsList: Locator;
  /** "Own patterns: 2" on the page. */
  readonly patternsSummary: Locator;
  /** Own patterns…: the patterns' sheet. */
  readonly openPatterns: Locator;
  /** In the patterns' sheet, as are Save, the error and git's rules. */
  readonly patterns: Locator;
  readonly savePatterns: Locator;
  readonly patternsError: Locator;
  readonly gitRules: Locator;

  constructor(private readonly window: AppWindow) {
    const id = (name: string): Locator => window.byId(name);
    this.details = id('folder-details');
    this.state = id('folder-state');
    this.facts = id('folder-facts');
    this.files = id('folder-files');
    this.history = id('folder-history');
    this.exchange = id('folder-exchange');
    this.open = id('folder-open');
    this.conflictsTable = id('folder-conflicts');
    this.problemsList = id('folder-problems');
    this.patternsSummary = id('folder-patterns-summary');
    this.openPatterns = id('folder-patterns-open');
    this.patterns = id('folder-patterns');
    this.savePatterns = id('folder-save-patterns');
    this.patternsError = id('folder-patterns-error');
    this.gitRules = id('folder-git-rules');
  }

  /** A file conflict's row (`conflict:<path>`, the path as the sync names it: `a.txt`, `docs/b.md`). */
  conflict(path: string): Locator {
    return this.window.byId(`conflict:${path}`);
  }

  /** A ref that moved on both sides (`diverged:refs/heads/main`). */
  diverged(ref: string): Locator {
    return this.window.byId(`diverged:${ref}`);
  }

  problem(kind: string): Locator {
    return this.window.byId(`folder-problem:${kind}`);
  }

  /** The shown conflicts and diverged refs, top to bottom. */
  async conflicts(): Promise<ConflictModel[]> {
    const rows = [...await this.conflictsTable.byId('conflict:*').queryAll(),
      ...await this.conflictsTable.byId('diverged:*').queryAll()];
    return rows.filter((row) => row.visible)
      .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0))
      .map((row) => ({ ...(row.model as unknown as ConflictModel), id: row.id ?? '' }));
  }

  /** Keeps one side of a conflict or a diverged ref: the button in its row. */
  async keep(row: Locator, side: 'local' | 'server'): Promise<void> {
    await row.byId(side === 'local' ? 'keep-local' : 'keep-server').click();
  }

  /** Opens the patterns' sheet unless it is open, types the own patterns (one a line) and saves them. */
  async savePatternLines(lines: readonly string[]): Promise<void> {
    if (!(await this.patterns.query())?.visible) {
      await this.openPatterns.click();
      await this.patterns.waitFor({ state: 'visible' });
    }
    await this.patterns.fill(lines.join('\n'));
    await this.savePatterns.click();
  }
}
