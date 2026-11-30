import { afterEach, describe, expect, it, vi } from 'vitest';
import * as authFeature from '@features/auth';
import { AccountLoginPageController } from './login';

describe('AccountLoginPageController', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  it('meldet Benutzer bei Klick auf #hm-passkey-login-btn an und navigiert zur ReturnUrl', async () => {
    document.body.innerHTML = `
      <div class="hm-auth-actions">
        <button type="button" id="hm-passkey-login-btn" data-return-url="/hydrants">
          Mit Passkey anmelden
        </button>
        <div id="hm-passkey-status" class="hm-alert hm-alert--error" hidden></div>
      </div>
    `;

    const signInSpy = vi.spyOn(authFeature, 'signInWithPasskey').mockResolvedValue('/hydrants');
    const navigateSpy = vi.fn();

    const controller = new AccountLoginPageController({ navigate: navigateSpy });
    controller.mount();

    const button = document.getElementById('hm-passkey-login-btn') as HTMLButtonElement;
    button.click();

    await vi.waitFor(() => {
      expect(navigateSpy).toHaveBeenCalledWith('/hydrants');
    });
    expect(signInSpy).toHaveBeenCalledWith('/hydrants', expect.any(AbortSignal));

    controller.dispose();
  });

  it('zeigt Fehler im #hm-passkey-status-Banner an und stellt den Button-Zustand wieder her', async () => {
    document.body.innerHTML = `
      <div class="hm-auth-actions">
        <button type="button" id="hm-passkey-login-btn" data-return-url="/">
          Mit Passkey anmelden
        </button>
        <div id="hm-passkey-status" class="hm-alert hm-alert--error" hidden></div>
      </div>
    `;

    vi.spyOn(authFeature, 'signInWithPasskey').mockRejectedValue(
      new Error('Passkey-Anmeldung fehlgeschlagen.')
    );

    const controller = new AccountLoginPageController({ navigate: vi.fn() });
    controller.mount();

    const button = document.getElementById('hm-passkey-login-btn') as HTMLButtonElement;
    const status = document.getElementById('hm-passkey-status') as HTMLElement;
    button.click();

    await vi.waitFor(() => {
      expect(status.hidden).toBe(false);
    });

    expect(status.textContent).toBe('Passkey-Anmeldung fehlgeschlagen.');
    expect(button.disabled).toBe(false);
    expect(button.textContent?.trim()).toBe('Mit Passkey anmelden');

    controller.dispose();
  });
});
