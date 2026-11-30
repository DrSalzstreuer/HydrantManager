import { BasePageController, bootstrapPage, type BasePageControllerOptions } from '@core/ui';
import { signInWithPasskey } from '@features/auth';
import { DomNotificationChannel } from '@shared/notifications';

export interface AccountLoginPageControllerOptions extends BasePageControllerOptions {
  navigate?: (url: string) => void;
  signIn?: (returnUrl?: string, signal?: AbortSignal) => Promise<string>;
}

/**
 * Seiten-Controller fuer /Account/Login (Passkey-Anmeldung & Statusbanner).
 */
export class AccountLoginPageController extends BasePageController {
  private readonly navigate: (url: string) => void;
  private readonly signIn: (returnUrl?: string, signal?: AbortSignal) => Promise<string>;

  public constructor(options: AccountLoginPageControllerOptions = {}) {
    super(options);
    this.navigate = options.navigate ?? ((url) => window.location.assign(url));
    this.signIn = options.signIn ?? signInWithPasskey;
  }

  protected onMount(): void {
    const passkeyButton = this.query<HTMLButtonElement>('#hm-passkey-login-btn');
    const statusBanner = this.query<HTMLElement>('#hm-passkey-status');

    if (statusBanner) {
      this.setNotificationChannel(new DomNotificationChannel(statusBanner));
    }

    if (passkeyButton) {
      this.on(passkeyButton, 'click', () => {
        void this.handlePasskeyLogin(passkeyButton);
      });
    }
  }

  private async handlePasskeyLogin(button: HTMLButtonElement): Promise<void> {
    this.clearNotifications();

    try {
      await this.runBusy(button, 'Passkey wird geprüft…', async (signal) => {
        const redirectUrl = await this.signIn(button.dataset.returnUrl, signal);
        if (!signal.aborted) {
          this.navigate(redirectUrl || '/');
        }
      });
    } catch (error) {
      this.handleError(error, 'Passkey-Anmeldung fehlgeschlagen.');
    }
  }
}

bootstrapPage(() => new AccountLoginPageController());
