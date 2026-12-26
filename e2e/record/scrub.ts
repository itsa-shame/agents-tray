import * as os from 'node:os';

/**
 * Removes what must not reach a fixture before an exchange is written: credentials in headers, values of secret-looking
 * JSON keys, tokens and personal details anywhere in text. Fixtures may be committed, so they stay white-label: the
 * person's home folder, email, account and organisation ids become placeholders.
 */
export const REDACTED = '<redacted>';

export interface ScrubOptions {
  /** The recording machine's home folder, written as `<home>`. */
  readonly home?: string;
  /** More literal values to remove (a user name, a machine name). */
  readonly extra?: readonly string[];
}

/** Headers whose values are credentials or identify the person, the account or the organisation. */
const SECRET_HEADERS = new Set([
  'authorization', 'proxy-authorization', 'x-api-key', 'cookie', 'set-cookie', 'x-goog-api-key',
  'anthropic-organization-id', 'anthropic-workspace-id', 'anthropic-routing-hint', 'x-organization-uuid', 'openai-organization',
  'openai-project', 'chatgpt-account-id', 'x-goog-user-project',
  // Client keys the vendors ship in their programs: not personal, but secret scanners flag them.
  'dd-api-key', 'statsig-api-key',
  // A request's number lets the vendor find the account it came from; Cloudflare's names the nearest data centre.
  'request-id', 'x-request-id', 'x-oai-request-id', 'x-cloud-trace-context', 'x-cloudaicompanion-trace-id', 'traceparent',
  'traceresponse', 'cf-ray', 'report-to', 'nel', 'sec-websocket-key', 'x-codex-turn-state',
]);

/** Connection-level headers: neither recorded nor replayed (the replay sets its own). */
export const HOP_HEADERS = new Set([
  'connection', 'keep-alive', 'transfer-encoding', 'content-length', 'content-encoding', 'host', 'upgrade',
  'proxy-connection', 'te', 'trailer', 'date', 'accept-encoding',
]);

/** JSON keys whose string values are secrets or identify someone (a tool's or a model's `name` stays). */
const SECRET_KEY = new RegExp('(token|secret|password|passwd|api[_-]?key|authorization|cookie|credential|email|e-mail|'
  + 'account[_-]?id|user[_-]?id|org(anization)?[_-]?id|device[_-]?id|machine[_-]?id|installation[_-]?id|anonymous[_-]?id|'
  + 'uuid|stable[_-]?id)', 'i');
const SECRET_KEYS = new Set(['sub', 'login', 'username', 'user_name', 'given_name', 'family_name', 'display_name',
  'full_name', 'nickname', 'organization_name', 'org_name', 'workspace_name', 'picture', 'avatar', 'avatar_url',
  'hostname', 'host_name', 'machine_name', 'computer_name', 'safety_identifier', 'signature', 'thoughtsignature',
  'encrypted_content',
  'x-codex-turn-state']);

/** Secrets and personal details by their shape, anywhere in text. */
const SECRET_PATTERNS: ReadonlyArray<[RegExp, string]> = [
  [/sk-ant-[A-Za-z0-9_-]{8,}/g, 'sk-ant-<redacted>'],
  [/sk-(proj-)?[A-Za-z0-9_-]{20,}/g, 'sk-<redacted>'],
  [/eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]*/g, '<jwt>'],
  [/ya29\.[A-Za-z0-9._-]+/g, 'ya29.<redacted>'],
  [/1\/\/[A-Za-z0-9_-]{20,}/g, '1//<redacted>'],
  [/AIza[A-Za-z0-9_-]{30,}/g, 'AIza<redacted>'],
  [/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/g, 'user@example.com'],
  // Account, organisation and device ids are UUIDs; Google avatars name the account; addresses name the machine.
  [/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/gi, '<uuid>'],
  [/(googleusercontent\.com\/a\/)[A-Za-z0-9_-]+/g, '$1<redacted>'],
  // OpenAI's user id and its sealed blobs; the vendors' ids of a request, an answer and a message.
  [/\buser-[A-Za-z0-9]{16,}/g, 'user-<redacted>'],
  [/\bgAAAAA[A-Za-z0-9_=-]{20,}/g, '<sealed>'],
  [/\b(req|resp|msg)_[A-Za-z0-9]{16,}/g, '$1_<redacted>'],
  // The account's own connectors (claude.ai MCP servers).
  [/\bmcpsrv_[A-Za-z0-9]+/g, 'mcpsrv_<redacted>'],
  [/\b(?:\d{1,3}\.){3}\d{1,3}\b/g, '<ip>'],
];

const BACKSLASH = String.fromCharCode(92);

export function scrubHeaders(headers: Readonly<Record<string, string | string[] | undefined>>,
  options: ScrubOptions): Record<string, string> {
  const scrubbed: Record<string, string> = {};
  for (const [name, value] of Object.entries(headers)) {
    const key = name.toLowerCase();
    if (value === undefined || HOP_HEADERS.has(key)) continue;

    const joined = Array.isArray(value) ? value.join(', ') : value;
    scrubbed[key] = SECRET_HEADERS.has(key) ? REDACTED : scrubText(joined, options);
  }
  return scrubbed;
}

/** A JSON value with secret keys' strings redacted and every other string scrubbed as text. */
export function scrubJson(value: unknown, options: ScrubOptions, key?: string): unknown {
  if (typeof value === 'string') return key !== undefined && isSecretKey(key) ? REDACTED : scrubText(value, options);
  if (Array.isArray(value)) return value.map((item) => scrubJson(item, options));
  if (value !== null && typeof value === 'object') {
    return Object.fromEntries(Object.entries(value).map(([name, item]) => [name, scrubJson(item, options, name)]));
  }
  return value;
}

export function scrubText(text: string, options: ScrubOptions): string {
  let scrubbed = text;
  for (const [pattern, replacement] of SECRET_PATTERNS) scrubbed = scrubbed.replace(pattern, replacement);
  for (const [literal, replacement] of literals(options)) scrubbed = scrubbed.split(literal).join(replacement);
  return scrubbed;
}

/**
 * A JSON value with every string redacted, numbers and booleans kept: for answers that describe the account (a profile,
 * account settings), where any string may name the person. Keys that are data rather than field names (a tool id with
 * its server, an address, an id) are replaced too. With `numbers`, numbers become 0 as well (dates, counts that
 * describe the account).
 */
export function redactStrings(value: unknown, numbers = false): unknown {
  if (typeof value === 'string') return REDACTED;
  if (typeof value === 'number') return numbers ? 0 : value;
  if (Array.isArray(value)) return value.map((item) => redactStrings(item, numbers));
  if (value !== null && typeof value === 'object') {
    return Object.fromEntries(Object.entries(value)
      .map(([name, item], index) => [DATA_KEY.test(name) ? `<key ${index + 1}>` : name, redactStrings(item, numbers)]));
  }
  return value;
}

const DATA_KEY = /[:/@.\s]|[0-9a-f]{8}-[0-9a-f]{4}|^[0-9a-f]{16,}$/i;

/** An event's or a body's data: JSON scrubbed by its keys, anything else as text. */
export function scrubData(data: string, options: ScrubOptions): string {
  try {
    return JSON.stringify(scrubJson(JSON.parse(data), options));
  } catch {
    return scrubText(data, options);
  }
}

function isSecretKey(key: string): boolean {
  return SECRET_KEY.test(key) || SECRET_KEYS.has(key.toLowerCase());
}

/**
 * The literal values to remove and what replaces them, longest first: the extra values, and the home folder as written
 * natively, with forward slashes and JSON-escaped (doubled backslashes).
 */
function literals(options: ScrubOptions): Array<[string, string]> {
  const pairs: Array<[string, string]> = (options.extra ?? []).map((value) => [value, REDACTED]);
  if (options.home) {
    const home = options.home;
    for (const form of [home, home.split(BACKSLASH).join('/'), home.split(BACKSLASH).join(BACKSLASH + BACKSLASH)]) {
      pairs.push([form, '<home>']);
    }
  }
  const unique = new Map(pairs.filter(([value]) => value.length >= 3));
  return [...unique.entries()].sort(([a], [b]) => b.length - a.length);
}

/**
 * This machine's user name and host name, removed from every exchange, unless one is a generic word that the
 * exchanges use anyway (`user` is the role of every prompt).
 */
export function machineNames(): string[] {
  return [os.userInfo().username, os.hostname()]
    .filter((name) => name.length >= 4 && !GENERIC_NAMES.has(name.toLowerCase()));
}

const GENERIC_NAMES = new Set(['user', 'users', 'admin', 'administrator', 'root', 'runner', 'ubuntu', 'tester', 'test',
  'guest', 'dev', 'developer', 'system', 'assistant', 'model', 'localhost']);
