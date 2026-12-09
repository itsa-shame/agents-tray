import { DEFAULT_TITLE, LAUNCH_ID_PATTERN } from '../constants';
import { asFields, nonEmptyString, stringList } from '../json';
import { RpcCodes, RpcError } from '../rpc/rpcError';
import { ParseResult } from '../types';

/** `ide.open`'s parameters, checked. */
export interface OpenParams {
  readonly launch: string;
  readonly folder: string;
  readonly title: string;
  readonly command: readonly [string, ...string[]];
}

function invalid(reason: string): ParseResult<never> {
  return { ok: false, reason };
}

/** Reads `ide.open`'s parameters: a launch id, a folder, a command (a list of strings) and an optional title. */
export function parseOpenParams(params: unknown): ParseResult<OpenParams> {
  const fields = asFields(params);
  if (fields === undefined) return invalid('the parameters are not an object');

  const launch = nonEmptyString(fields, 'launch');
  if (launch === undefined || !LAUNCH_ID_PATTERN.test(launch)) return invalid('launch is not an id of 32 lower-case hex digits');

  const folder = nonEmptyString(fields, 'folder');
  if (folder === undefined) return invalid('there is no folder');

  const command = stringList(fields, 'command');
  if (command === undefined) return invalid('there is no command (a list of strings)');

  if (fields.title !== undefined && fields.title !== null && typeof fields.title !== 'string') {
    return invalid('title is not a string');
  }
  const title = nonEmptyString(fields, 'title') ?? DEFAULT_TITLE;

  return { ok: true, value: { launch, folder, title, command } };
}

/** `ide.focus`'s and `ide.close`'s `launch`; a missing one is an error answer (-32602). */
export function launchParam(params: unknown): string {
  const launch = asFields(params)?.launch;
  if (typeof launch !== 'string') throw new RpcError(RpcCodes.invalidParams, 'launch is missing or not a string.');
  return launch;
}
