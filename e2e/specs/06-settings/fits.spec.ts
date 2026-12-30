import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { CLIENT } from '../../services/clients';

/**
 * The pages whose last part is a table of any length, by the id of its rows: a long one may scroll, down to
 * `TABLE_MIN_HEIGHT` of it; nothing else on the page may.
 */
const GROWING_TABLES: Record<string, string> = {
  Configurations: 'configurations-rows', Method: 'method-apps', Mcp: 'tokens-rows',
};
/** Four rows. */
const TABLE_MIN_HEIGHT = 112;
/** A page is measured once its layout has settled: two readings in a row agree. */
const SETTLE_MS = 250;

test.describe('Settings: no page hides anything', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('SET-59 · the tree and every page fit the window as it opens, in both languages',
    cases('SET-59'), async ({ settings }) => {
      const hidden: Record<string, number> = {};
      await settings.open('Language');
      for (const language of ['En', 'Ru']) {
        if (language !== 'En') {
          await settings.goTo('Language');
          await settings.language.select.waitFor({ state: 'visible' });
          await settings.language.select.select(language);
          await settings.apply.click();
        }
        const nav = (await settings.info())?.hiddenNavHeight ?? 0;
        if (nav > 0) hidden[`${language} tree`] = nav;
        for (const page of CLIENT.settingsPages) {
          await settings.goTo(page);
          const height = await settledHeight(() => settings.hiddenHeight());
          const table = GROWING_TABLES[page] ? await settings.byId(GROWING_TABLES[page]).query() : null;
          const rows = Math.max(0, (table?.bounds?.height ?? 0) - TABLE_MIN_HEIGHT);
          if (height > rows) hidden[`${language} ${page}`] = Math.round(height - rows);
        }
      }
      expect(hidden).toEqual({});
    });
});

async function settledHeight(measure: () => Promise<number>): Promise<number> {
  let last = -1;
  for (;;) {
    await new Promise((resolve) => setTimeout(resolve, SETTLE_MS));
    const height = await measure();
    if (height === last) return height;
    last = height;
  }
}
