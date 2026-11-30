import { afterEach, describe, expect, it, vi } from 'vitest';
import * as authFeature from '@features/auth';
import { AccountManagePageController } from './manage';

describe('AccountManagePageController', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  it('rendert TOTP-QR-Codes und registriert Passkeys ueber #hm-passkey-register-btn', async () => {
    document.body.innerHTML = `
      <div id="hm-totp-qr" data-authenticator-uri="otpauth://totp/HydrantManager:admin"></div>
      <input id="hm-passkey-name" type="text" value="Dienstgeraet" />
      <button type="button" id="hm-passkey-register-btn">Neuen Passkey registrieren</button>
      <div id="hm-passkey-register-status" class="hm-alert hm-alert--error" hidden></div>
    `;

    const qrSpy = vi.spyOn(authFeature, 'renderTotpQrCodes').mockResolvedValue();
    const registerSpy = vi.spyOn(authFeature, 'registerPasskey').mockResolvedValue();
    const reloadSpy = vi.fn();

    const controller = new AccountManagePageController({ reload: reloadSpy });
    controller.mount();

    expect(qrSpy).toHaveBeenCalledTimes(1);

    const button = document.getElementById('hm-passkey-register-btn') as HTMLButtonElement;
    button.click();

    await vi.waitFor(() => {
      expect(reloadSpy).toHaveBeenCalledTimes(1);
    });
    expect(registerSpy).toHaveBeenCalledWith('Dienstgeraet', expect.any(AbortSignal));

    controller.dispose();
  });

  it('zeigt Registrierungsfehler im Status-Banner an und setzt den Button zurueck', async () => {
    document.body.innerHTML = `
      <input id="hm-passkey-name" type="text" value="" />
      <button type="button" id="hm-passkey-register-btn">Neuen Passkey registrieren</button>
      <div id="hm-passkey-register-status" class="hm-alert hm-alert--error" hidden></div>
    `;

    vi.spyOn(authFeature, 'renderTotpQrCodes').mockResolvedValue();
    vi.spyOn(authFeature, 'registerPasskey').mockRejectedValue(
      new Error('Passkey konnte nicht erstellt werden.')
    );

    const controller = new AccountManagePageController({ reload: vi.fn() });
    controller.mount();

    const button = document.getElementById('hm-passkey-register-btn') as HTMLButtonElement;
    const status = document.getElementById('hm-passkey-register-status') as HTMLElement;
    button.click();

    await vi.waitFor(() => {
      expect(status.hidden).toBe(false);
    });

    expect(status.textContent).toBe('Passkey konnte nicht erstellt werden.');
    expect(button.disabled).toBe(false);
    expect(button.textContent).toBe('Neuen Passkey registrieren');

    controller.dispose();
  });
});
