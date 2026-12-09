/** The launches this window runs: launch id -> its terminal tab, while the tab is open. */
export class LaunchRegistry<T> {
  private entries: ReadonlyMap<string, T> = new Map();

  add(id: string, terminal: T): void {
    this.entries = new Map([...this.entries, [id, terminal]]);
  }

  terminalOf(id: string): T | undefined {
    return this.entries.get(id);
  }

  knows(id: string): boolean {
    return this.entries.has(id);
  }

  /** Forgets a terminal that closed; returns the ids of the launches it ran (normally one). */
  remove(terminal: T): readonly string[] {
    const gone = [...this.entries].filter(([, known]) => known === terminal).map(([id]) => id);
    if (gone.length > 0) this.entries = new Map([...this.entries].filter(([, known]) => known !== terminal));
    return gone;
  }

  /** The ids of the launches whose tabs are open, for `ide.attach` `launches`. */
  ids(): readonly string[] {
    return [...this.entries.keys()];
  }
}
