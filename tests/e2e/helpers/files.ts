import * as fs from 'node:fs';
import * as path from 'node:path';

/** A JSON file's content; an empty object while the file does not exist. */
export function readJson<T extends object = Record<string, unknown>>(file: string): Partial<T> {
  return fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) as Partial<T> : {};
}

/** A text file's content; empty while the file does not exist. */
export function readText(file: string): string {
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '';
}

/** Every `.json` file of a folder that parses, in no particular order; none while the folder does not exist. */
export function readJsonFiles<T = Record<string, unknown>>(folder: string): T[] {
  if (!fs.existsSync(folder)) return [];

  return fs.readdirSync(folder).filter((name) => name.endsWith('.json')).flatMap((name) => {
    try {
      return [JSON.parse(fs.readFileSync(path.join(folder, name), 'utf8')) as T];
    } catch {
      // A record being written: read again later.
      return [];
    }
  });
}
