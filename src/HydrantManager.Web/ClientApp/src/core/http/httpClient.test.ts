import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import type { UiNotification } from '@shared/notifications';
import { isValidTraceParent, isValidUuid } from '@core/utils';
import { ApiError, extractApiError } from './apiError';
import { HttpClient, httpClient } from './httpClient';

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterEach(() => {
  mockServer.resetHandlers();
  document.head.innerHTML = '';
  document.body.innerHTML = '';
});
afterAll(() => mockServer.close());

describe('Zentraler HttpClient & Fehlerbehandlung', () => {
  it('sendet Anti-Forgery-Token aus Meta-Tag oder Hidden-Input im RequestVerificationToken-Header', async () => {
    const meta = document.createElement('meta');
    meta.name = 'request-verification-token';
    meta.content = 'anti-xsrf-token-123';
    document.head.appendChild(meta);

    let capturedToken: string | null = null;
    mockServer.use(
      http.post('http://localhost/api/ping', ({ request }) => {
        capturedToken = request.headers.get('RequestVerificationToken');
        return HttpResponse.json({ ok: true });
      })
    );

    const data = await httpClient.post<{ ok: boolean }>('/api/ping', {});
    expect(data.ok).toBe(true);
    expect(capturedToken).toBe('anti-xsrf-token-123');

    document.head.innerHTML = '';
    document.body.innerHTML =
      '<input type="hidden" name="__RequestVerificationToken" value="blazor-xsrf-456" />';

    await httpClient.post<{ ok: boolean }>('/api/ping', {});
    expect(capturedToken).toBe('blazor-xsrf-456');
  });

  it('sendet Bearer-Token, W3C traceparent, optionales X-Diagnostic-Consent und UUIDv7 Idempotency-Key', async () => {
    let capturedAuth: string | null = null;
    let capturedAntiForgery: string | null = null;
    let capturedTraceParent: string | null = null;
    let capturedIdempotencyKey: string | null = null;
    let capturedConsent: string | null = null;
    let getIdempotencyKey: string | null = 'should-not-exist';

    mockServer.use(
      http.get('http://localhost/api/check', ({ request }) => {
        getIdempotencyKey = request.headers.get('Idempotency-Key');
        return HttpResponse.json({ items: [1] });
      }),
      http.post('http://localhost/api/mutate', ({ request }) => {
        capturedAuth = request.headers.get('Authorization');
        capturedAntiForgery = request.headers.get('RequestVerificationToken');
        capturedTraceParent = request.headers.get('traceparent');
        capturedIdempotencyKey = request.headers.get('Idempotency-Key');
        capturedConsent = request.headers.get('X-Diagnostic-Consent');
        return HttpResponse.json({ saved: true }, { headers: { 'Idempotent-Replayed': 'true' } });
      })
    );

    const client = new HttpClient({
      getAccessToken: () => 'jwt-token-xyz',
      getAntiForgeryToken: () => 'ignored-when-bearer',
      getDiagnosticConsent: () => true
    });

    await client.get<{ items: number[] }>('/api/check');
    expect(getIdempotencyKey).toBeNull();

    const response = await client.request<{ saved: boolean }>({
      method: 'POST',
      url: '/api/mutate',
      data: { name: 'H-01' }
    });

    expect(response.data.saved).toBe(true);
    expect(response.idempotentReplayed).toBe(true);
    expect(capturedAuth).toBe('Bearer jwt-token-xyz');
    expect(capturedAntiForgery).toBeNull();
    expect(isValidTraceParent(capturedTraceParent)).toBe(true);
    expect(isValidUuid(capturedIdempotencyKey)).toBe(true);
    expect(capturedConsent).toBe('true');
  });

  it('loest bei Fehlern die UI-Benachrichtigung aus und unterdrueckt sie bei suppressErrorNotification', async () => {
    mockServer.use(
      http.get('http://localhost/api/fail', () =>
        HttpResponse.json(
          {
            code: 'Hydrant.NotFound',
            message: 'Hydrant wurde nicht gefunden.',
            type: 'NotFound'
          },
          { status: 404 }
        )
      )
    );

    const notifications: UiNotification[] = [];
    const client = new HttpClient({
      onNotification: (notification) => notifications.push(notification)
    });

    let caughtError: unknown = null;
    try {
      await client.get('/api/fail');
    } catch (error) {
      caughtError = error;
    }

    expect(caughtError).toBeInstanceOf(ApiError);
    expect(extractApiError(caughtError).code).toBe('Hydrant.NotFound');
    expect(notifications).toHaveLength(1);
    expect(notifications[0].severity).toBe('error');
    expect(notifications[0].message).toBe('Hydrant wurde nicht gefunden.');

    await expect(
      client.get('/api/fail', { suppressErrorNotification: true })
    ).rejects.toBeInstanceOf(ApiError);
    expect(notifications).toHaveLength(1);
  });

  it('bricht laufende Requests sauber per AbortSignal oder Timeout ab ohne Fehlermeldung bei Abort', async () => {
    mockServer.use(
      http.get('http://localhost/api/slow', async ({ request }) => {
        await new Promise<void>((resolve) => {
          const timerId = setTimeout(resolve, 250);
          request.signal.addEventListener(
            'abort',
            () => {
              clearTimeout(timerId);
              resolve();
            },
            { once: true }
          );
        });
        return HttpResponse.json({ ok: true });
      })
    );

    const notifySpy = vi.fn();
    const client = new HttpClient({ onNotification: notifySpy });
    const abortController = new AbortController();

    const abortedPromise = client.get('/api/slow', { signal: abortController.signal });
    abortController.abort();

    await expect(abortedPromise).rejects.toMatchObject({
      isAborted: true,
      kind: 'aborted'
    });
    expect(notifySpy).not.toHaveBeenCalled();

    await expect(client.get('/api/slow', { timeoutMs: 25 })).rejects.toMatchObject({
      isTimeout: true,
      kind: 'timeout'
    });
    expect(notifySpy).toHaveBeenCalledTimes(1);
  });
});
