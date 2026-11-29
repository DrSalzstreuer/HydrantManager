import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest';
import { extractApiError } from './apiError';
import { httpClient } from './httpClient';

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterEach(() => {
  mockServer.resetHandlers();
  document.head.innerHTML = '';
});
afterAll(() => mockServer.close());

describe('Zentraler httpClient & Fehlerextraktion', () => {
  it('sendet das Anti-Forgery-Token automatisch im RequestVerificationToken-Header mit', async () => {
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

    const response = await httpClient.post<{ ok: boolean }>('/api/ping', {});

    expect(response.data.ok).toBe(true);
    expect(capturedToken).toBe('anti-xsrf-token-123');
  });

  it('liest strukturierte API-Fehler ueber extractApiError sauber aus', async () => {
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

    let extractedCode = '';
    let extractedMessage = '';
    try {
      await httpClient.get('/api/fail');
    } catch (error) {
      const apiError = extractApiError(error);
      extractedCode = apiError.code;
      extractedMessage = apiError.message;
    }

    expect(extractedCode).toBe('Hydrant.NotFound');
    expect(extractedMessage).toBe('Hydrant wurde nicht gefunden.');
  });
});
