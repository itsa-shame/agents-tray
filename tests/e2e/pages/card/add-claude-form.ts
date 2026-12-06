import type { AppWindow, Locator } from '../../services/engine/locator';

/** The card's form for a Claude subscription from a setup token ("+" → Claude): name, token, Get a token…, Add. */
export class AddClaudeForm {
  readonly name: Locator;
  readonly token: Locator;
  readonly getToken: Locator;
  readonly error: Locator;
  readonly confirm: Locator;

  constructor(window: AppWindow) {
    this.name = window.byId('card-add-name');
    this.token = window.byId('card-add-token');
    this.getToken = window.byId('card-add-get-token');
    this.error = window.byId('card-add-error');
    this.confirm = window.byId('card-add-confirm');
  }

  /** Names the subscription, pastes the token and adds it. */
  async add(name: string, token: string): Promise<void> {
    await this.name.fill(name);
    await this.token.fill(token);
    await this.confirm.click();
  }
}
