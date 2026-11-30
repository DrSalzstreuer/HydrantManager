import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import * as authFeature from '@features/auth';
import { AccountManagePageController } from './manage';

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterAll(() => mockServer.close());

class MockPublicKeyCredential {}

describe('AccountManagePageController', () => {
  afterEach(() => {
    mockServer.resetHandlers();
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

  it('unterdrueckt Fehlerbanner und hm:notification beim Dispose waehrend Passkey-Registrierung', async () => {
    document.body.innerHTML = `
      <input id="hm-passkey-name" type="text" value="Dienstgeraet" />
      <button type="button" id="hm-passkey-register-btn">Neuen Passkey registrieren</button>
      <div id="hm-passkey-register-status" class="hm-alert hm-alert--error" hidden></div>
    `;

    vi.stubGlobal('PublicKeyCredential', MockPublicKeyCredential);
    const createCredentialSpy = vi.fn(
      ({ signal }: { signal?: AbortSignal }) =>
        new Promise((_resolve, reject) => {
          signal?.addEventListener('abort', () => {
            reject(new DOMException('The operation was aborted.', 'AbortError'));
          });
        })
    );
    Object.defineProperty(navigator, 'credentials', {
      configurable: true,
      value: { get: vi.fn(), create: createCredentialSpy }
    });

    mockServer.use(
      http.post('http://localhost/Account/Manage/PasskeyCreationOptions', () =>
        HttpResponse.json({
          rp: { name: 'HydrantManager', id: 'localhost' },
          user: { id: 'AQID', name: 'admin@hydrantmanager.local', displayName: 'Admin' },
          challenge: 'AQID',
          pubKeyCredParams: [{ type: 'public-key', alg: -7 }]
        })
      )
    );

    const notificationEvents: unknown[] = [];
    const status = document.getElementById('hm-passkey-register-status') as HTMLElement;
    const button = document.getElementById('hm-passkey-register-btn') as HTMLButtonElement;
    status.addEventListener('hm:notification', (event) => {
      notificationEvents.push((event as CustomEvent).detail);
    });

    const controller = new AccountManagePageController({ reload: vi.fn() });
    controller.mount();
    button.click();

    await vi.waitFor(() => {
      expect(createCredentialSpy).toHaveBeenCalledTimes(1);
    });

    controller.dispose();

    await vi.waitFor(() => {
      expect(button.disabled).toBe(false);
    });

    expect(status.hidden).toBe(true);
    expect(status.textContent).toBe('');
    expect(notificationEvents).toHaveLength(0);
    expect(button.textContent).toBe('Neuen Passkey registrieren');
  });

  it('leitet Fehler beim Rendern von TOTP-QR-Codes sauber ueber handleError weiter', async () => {
    document.body.innerHTML = `
      <div id="hm-totp-qr" data-authenticator-uri="corrupt-uri"></div>
      <div id="hm-passkey-register-status" class="hm-alert hm-alert--error" hidden></div>
    `;

    const status = document.getElementById('hm-passkey-register-status') as HTMLElement;
    const controller = new AccountManagePageController({
      reload: vi.fn(),
      renderQrCodes: vi.fn().mockRejectedValue(new Error('QR-Rendering fehlgeschlagen.'))
    });

    controller.mount();

    await vi.waitFor(() => {
      expect(status.hidden).toBe(false);
    });

    expect(status.textContent).toBe('QR-Rendering fehlgeschlagen.');
    controller.dispose();
  });
});
