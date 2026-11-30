import { ApiError } from '@core/http';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { registerPasskey, signInWithPasskey } from './passkeyClient';

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterEach(() => {
  mockServer.resetHandlers();
  vi.restoreAllMocks();
});
afterAll(() => mockServer.close());

class MockPublicKeyCredential {
  public readonly id = 'cred-1';
  public readonly rawId = new Uint8Array([1, 2, 3]).buffer;
  public readonly type = 'public-key' as const;
  public readonly authenticatorAttachment = 'platform';
  public readonly response: unknown;

  public constructor(response: unknown) {
    this.response = response;
  }

  public getClientExtensionResults(): AuthenticationExtensionsClientOutputs {
    return {};
  }

  public toJSON(): Record<string, unknown> {
    return { id: this.id, type: this.type, response: this.response };
  }
}

describe('Passkey-Client (WebAuthn)', () => {
  it('fuehrt die Passkey-Anmeldung komplett ueber AuthApiController aus', async () => {
    vi.stubGlobal('PublicKeyCredential', MockPublicKeyCredential);
    Object.defineProperty(navigator, 'credentials', {
      configurable: true,
      value: {
        get: vi.fn(async () => new MockPublicKeyCredential({ signature: 'sig' })),
        create: vi.fn()
      }
    });

    let capturedReturnUrl: string | undefined;
    mockServer.use(
      http.post('http://localhost/Account/PasskeyRequestOptions', () =>
        HttpResponse.json({
          challenge: 'AQID',
          rpId: 'localhost'
        })
      ),
      http.post('http://localhost/Account/PasskeyLogin', async ({ request }) => {
        const body = (await request.json()) as { returnUrl?: string };
        capturedReturnUrl = body.returnUrl;
        return HttpResponse.json({ redirectUrl: '/routes' });
      })
    );

    const redirectUrl = await signInWithPasskey('/routes');
    expect(redirectUrl).toBe('/routes');
    expect(capturedReturnUrl).toBe('/routes');
  });

  it('wandelt Server-Fehler im Format { error } sauber in lesbare Fehlermeldungen um', async () => {
    vi.stubGlobal('PublicKeyCredential', MockPublicKeyCredential);
    Object.defineProperty(navigator, 'credentials', {
      configurable: true,
      value: {
        get: vi.fn(async () => new MockPublicKeyCredential({ signature: 'sig' })),
        create: vi.fn()
      }
    });

    mockServer.use(
      http.post('http://localhost/Account/PasskeyRequestOptions', () =>
        HttpResponse.json({ challenge: 'AQID' })
      ),
      http.post('http://localhost/Account/PasskeyLogin', () =>
        HttpResponse.json({ error: 'Passkey unbekannt.' }, { status: 401 })
      )
    );

    await expect(signInWithPasskey('/')).rejects.toThrow('Passkey unbekannt.');
  });

  it('registriert einen neuen Passkey unter /Account/Manage/RegisterPasskey', async () => {
    vi.stubGlobal('PublicKeyCredential', MockPublicKeyCredential);
    Object.defineProperty(navigator, 'credentials', {
      configurable: true,
      value: {
        get: vi.fn(),
        create: vi.fn(async () => new MockPublicKeyCredential({ attestationObject: 'att' }))
      }
    });

    let capturedName = '';
    mockServer.use(
      http.post('http://localhost/Account/Manage/PasskeyCreationOptions', () =>
        HttpResponse.json({
          rp: { name: 'HydrantManager', id: 'localhost' },
          user: { id: 'AQID', name: 'admin@hydrantmanager.local', displayName: 'Admin' },
          challenge: 'AQID',
          pubKeyCredParams: [{ type: 'public-key', alg: -7 }]
        })
      ),
      http.post('http://localhost/Account/Manage/RegisterPasskey', async ({ request }) => {
        const body = (await request.json()) as { name: string };
        capturedName = body.name;
        return HttpResponse.json({ succeeded: true });
      })
    );

    await registerPasskey('Arbeits-Laptop');
    expect(capturedName).toBe('Arbeits-Laptop');
  });

  it('wirft WebAuthn-AbortError bei signInWithPasskey direkt als Abbruch weiter', async () => {
    vi.stubGlobal('PublicKeyCredential', MockPublicKeyCredential);
    const abortController = new AbortController();

    Object.defineProperty(navigator, 'credentials', {
      configurable: true,
      value: {
        get: vi.fn(
          ({ signal }: { signal?: AbortSignal }) =>
            new Promise((_resolve, reject) => {
              signal?.addEventListener('abort', () => {
                reject(new DOMException('The operation was aborted.', 'AbortError'));
              });
            })
        ),
        create: vi.fn()
      }
    });

    mockServer.use(
      http.post('http://localhost/Account/PasskeyRequestOptions', () =>
        HttpResponse.json({ challenge: 'AQID', rpId: 'localhost' })
      )
    );

    const signInPromise = signInWithPasskey('/', abortController.signal);
    await vi.waitFor(() => {
      expect(navigator.credentials.get).toHaveBeenCalledTimes(1);
    });
    abortController.abort();

    const caughtError = await signInPromise.catch((error: unknown) => error);
    expect(ApiError.fromUnknown(caughtError).isAborted).toBe(true);
  });

  it('wirft WebAuthn-AbortError bei registerPasskey direkt als Abbruch weiter', async () => {
    vi.stubGlobal('PublicKeyCredential', MockPublicKeyCredential);
    const abortController = new AbortController();

    Object.defineProperty(navigator, 'credentials', {
      configurable: true,
      value: {
        get: vi.fn(),
        create: vi.fn(
          ({ signal }: { signal?: AbortSignal }) =>
            new Promise((_resolve, reject) => {
              signal?.addEventListener('abort', () => {
                reject(new DOMException('The operation was aborted.', 'AbortError'));
              });
            })
        )
      }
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

    const registerPromise = registerPasskey('Dienstgeraet', abortController.signal);
    await vi.waitFor(() => {
      expect(navigator.credentials.create).toHaveBeenCalledTimes(1);
    });
    abortController.abort();

    const caughtError = await registerPromise.catch((error: unknown) => error);
    expect(ApiError.fromUnknown(caughtError).isAborted).toBe(true);
  });
});
