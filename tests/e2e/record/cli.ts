import * as os from 'node:os';
import * as path from 'node:path';
import { RECORDED_HOSTS, Recorder } from './recorder';
import { machineNames } from './scrub';

/**
 * `pnpm record [--out <file>] [--port <n>]`: records real agents' exchanges with their backends (docs/testing/harness,
 * "Record mode"). Prints how to point each agent at the recorder, then records until Ctrl+C. Fixtures go to
 * tests/e2e/.recordings (not committed); one moves into tests/e2e/recorded once read through.
 */
async function main(): Promise<void> {
  const args = process.argv.slice(2);
  const option = (name: string): string | undefined => {
    const index = args.indexOf(name);
    return index >= 0 ? args[index + 1] : undefined;
  };
  const out = path.resolve(option('--out')
    ?? path.join(__dirname, '..', '..', '.recordings', `${new Date().toISOString().replace(/[:.]/g, '-')}.jsonl`));
  const port = Number(option('--port') ?? 0);

  const recorder = new Recorder({ out, hosts: RECORDED_HOSTS, scrub: { home: os.homedir(), extra: machineNames() } });
  const base = await recorder.start(port);
  console.log(`Recording to ${out}`);
  console.log('Point the agents at the recorder, with neutral prompts (the fixture may be committed):');
  console.log(`  Claude Code     ANTHROPIC_BASE_URL=${base}/api.anthropic.com claude`);
  console.log(`  Codex (ChatGPT) codex -c chatgpt_base_url=${base}/chatgpt.com/backend-api/`);
  console.log(`  Codex (API key) codex -c openai_base_url=${base}/api.openai.com/v1`);
  console.log(`  Antigravity     CODE_ASSIST_ENDPOINT=${base}/cloudcode-pa.googleapis.com agy`);
  console.log('Credentials, account ids, emails, the home folder and the user name are removed as exchanges are written.');
  console.log('Ctrl+C stops.');

  process.on('SIGINT', () => {
    void recorder.stop().then(() => {
      console.log(`\n${recorder.recorded} exchange(s) in ${out}`);
      process.exit(0);
    });
  });
}

main().catch((error: Error) => {
  console.error(`record: ${error.message}`);
  process.exit(1);
});
