import { BasePageController, bootstrapPage, type BasePageControllerOptions } from '@core/ui';
import { registerPasskey, renderTotpQrCodes } from '@features/auth';
import { DomNotificationChannel } from '@shared/notifications';

export interface AccountManagePageControllerOptions extends BasePageControllerOptions {
  reload?: () => void;
  register?: (name: string, signal?: AbortSignal) => Promise<void>;
  renderQrCodes?: (selector?: string, root?: ParentNode) => Promise<void>;
}

/**
 * Seiten-Controller fuer /Account/Manage/* (TOTP-QR-Code & Passkey-Registrierung).
 */
export class AccountManagePageController extends BasePageController {
  private readonly reload: () => void;
  private readonly register: (name: string, signal?: AbortSignal) => Promise<void>;
  private readonly renderQrCodes: (selector?: string, root?: ParentNode) => Promise<void>;

  public constructor(options: AccountManagePageControllerOptions = {}) {
    super(options);
    this.reload = options.reload ?? (() => window.location.reload());
    this.register = options.register ?? registerPasskey;
    this.renderQrCodes = options.renderQrCodes ?? renderTotpQrCodes;
  }

  protected onMount(): void {
    const registerButton = this.query<HTMLButtonElement>('#hm-passkey-register-btn');
    const nameInput = this.query<HTMLInputElement>('#hm-passkey-name');
    const statusBanner = this.query<HTMLElement>('#hm-passkey-register-status');

    if (statusBanner) {
      this.setNotificationChannel(new DomNotificationChannel(statusBanner));
    }

    void this.initializeTotpQrCodes();

    if (registerButton) {
      this.on(registerButton, 'click', () => {
        void this.handlePasskeyRegistration(registerButton, nameInput);
      });
    }
  }

  private async initializeTotpQrCodes(): Promise<void> {
    try {
      await this.renderQrCodes('[data-authenticator-uri]', this.root);
    } catch (error) {
      this.handleError(error, 'TOTP-QR-Code konnte nicht gerendert werden.');
    }
  }

  private async handlePasskeyRegistration(
    button: HTMLButtonElement,
    nameInput: HTMLInputElement | null
  ): Promise<void> {
    this.clearNotifications();

    try {
      await this.runBusy(button, 'Passkey wird erstellt…', async (signal) => {
        await this.register(nameInput?.value ?? '', signal);
        if (!signal.aborted) {
          this.reload();
        }
      });
    } catch (error) {
      this.handleError(error, 'Passkey konnte nicht erstellt werden.');
    }
  }
}

bootstrapPage(() => new AccountManagePageController());
