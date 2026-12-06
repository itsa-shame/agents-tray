import type { Hub } from '../services/hub/hub';
import type { SinkRecord } from '../services/hub/types';

/** "METHOD host path" of each request programs sent to the hub's copy of the internet, in order. */
export function netCalls(hub: Hub, host?: string): string[] {
  return hub.net(host).map((record: SinkRecord) => `${record.method} ${record.host}${record.path}`);
}

/** The bodies sent to one host and path. */
export function netBodies<T = unknown>(hub: Hub, host: string, path: string): T[] {
  return hub.net(host).filter((record) => record.path === path).map((record) => record.body as T);
}
