/** A JSON object's fields, as read from a file: nothing about their types is known yet. */
export type JsonFields = Readonly<Record<string, unknown>>;

/** The text parsed as a JSON object, or undefined when it is not JSON or not an object. */
export function parseJsonObject(text: string): JsonFields | undefined {
  let value: unknown;
  try {
    value = JSON.parse(text);
  } catch {
    return undefined; // not JSON: the caller reports the file as unreadable
  }
  return typeof value === 'object' && value !== null && !Array.isArray(value) ? (value as JsonFields) : undefined;
}

/** A value's fields when it is a JSON object (not null, not an array), else undefined. */
export function asFields(value: unknown): JsonFields | undefined {
  return typeof value === 'object' && value !== null && !Array.isArray(value) ? (value as JsonFields) : undefined;
}

/** A field that is a non-empty string, else undefined. */
export function nonEmptyString(fields: JsonFields, name: string): string | undefined {
  const value = fields[name];
  return typeof value === 'string' && value.length > 0 ? value : undefined;
}

/** A field that is a non-empty array of strings, else undefined. */
export function stringList(fields: JsonFields, name: string): readonly [string, ...string[]] | undefined {
  const value = fields[name];
  if (!Array.isArray(value) || value.length === 0) return undefined;
  if (!value.every((part): part is string => typeof part === 'string')) return undefined;
  return value as unknown as readonly [string, ...string[]];
}

/** A field that is a positive integer, else undefined. */
export function positiveInteger(fields: JsonFields, name: string): number | undefined {
  const value = fields[name];
  return typeof value === 'number' && Number.isInteger(value) && value >= 1 ? value : undefined;
}
