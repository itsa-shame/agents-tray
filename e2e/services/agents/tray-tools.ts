import { spawn, type ChildProcess } from 'node:child_process';
import * as readline from 'node:readline';
import { CLIENT } from '../clients';
import { processEnv } from '../sandbox/environment';
import type { Sandbox } from '../sandbox/sandbox';

const CALL_TIMEOUT_MS = 90_000;

/** The tray's MCP server as an agent's settings name it; the token is in its variables. */
export interface ToolsEntry {
  readonly args: readonly string[];
  readonly env?: Readonly<Record<string, string>>;
}

export interface ToolAnswer {
  readonly text: string;
  readonly isError: boolean;
}

/**
 * The tray's MCP server as an agent runs it (`agents-toolkit-cli mcp`, with the arguments and the variables the tray wrote
 * into the agent's settings), and the agent's side of it: the calls of its tools.
 */
export class TrayTools {
  private readonly answers = new Map<number, (result: unknown) => void>();
  private nextId = 1;

  private constructor(private readonly child: ChildProcess) {
    readline.createInterface({ input: child.stdout! }).on('line', (line) => {
      const message = JSON.parse(line) as { id?: number; result?: unknown };
      if (message.id !== undefined) this.answers.get(message.id)?.(message.result);
    });
  }

  static start(sandbox: Sandbox, entry: ToolsEntry): TrayTools {
    return new TrayTools(spawn(CLIENT.cli(sandbox.dataDir), [...entry.args],
      { env: { ...processEnv(sandbox), ...entry.env }, cwd: sandbox.home, windowsHide: true, stdio: ['pipe', 'pipe', 'ignore'] }));
  }

  async names(): Promise<string[]> {
    const { tools } = await this.request<{ tools: Array<{ name: string }> }>('tools/list', {});
    return tools.map((tool) => tool.name);
  }

  async call(name: string, args: Readonly<Record<string, unknown>>): Promise<ToolAnswer> {
    const result = await this.request<{ content: Array<{ text: string }>; isError: boolean }>('tools/call',
      { name, arguments: args });
    return { text: result.content[0].text, isError: result.isError };
  }

  /** Ends it as the agent does: its input closes. */
  stop(): void {
    this.child.stdin!.end();
  }

  private request<T>(method: string, params: Readonly<Record<string, unknown>>): Promise<T> {
    const id = this.nextId++;
    return new Promise<T>((resolve, reject) => {
      const timer = setTimeout(() => reject(new Error(`${method}: no answer in ${CALL_TIMEOUT_MS} ms`)), CALL_TIMEOUT_MS);
      this.answers.set(id, (result) => {
        clearTimeout(timer);
        this.answers.delete(id);
        resolve(result as T);
      });
      this.child.stdin!.write(`${JSON.stringify({ jsonrpc: '2.0', id, method, params })}\n`);
    });
  }
}
