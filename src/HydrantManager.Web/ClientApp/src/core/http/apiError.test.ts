import { AxiosError, AxiosHeaders } from 'axios';
import { describe, expect, it } from 'vitest';
import { ApiError, extractApiError } from './apiError';

function createAxiosResponseError(
  status: number,
  data: unknown,
  headers: Record<string, string> = {}
): AxiosError {
  const responseHeaders = new AxiosHeaders(headers);
  const config = { headers: new AxiosHeaders() };
  return new AxiosError(
    `Request failed with status code ${status}`,
    AxiosError.ERR_BAD_REQUEST,
    config,
    undefined,
    {
      status,
      statusText: 'Error',
      headers: responseHeaders,
      config,
      data
    }
  );
}

describe('ApiError und extractApiError', () => {
  it('normalisiert Domain-Error-Antworten mit numerischem ErrorType und ConcurrencyDetails', () => {
    const axiosError = createAxiosResponseError(409, {
      code: 'Hydrant.ConcurrencyConflict',
      message: 'Hydrant wurde zwischenzeitlich geaendert.',
      type: 4,
      concurrencyDetails: {
        entityId: 'hyd-1',
        currentRowVersionBase64: 'AAAAAAAAB9E=',
        conflicts: [
          {
            fieldName: 'Street',
            baseValue: 'Alt',
            incomingValue: 'Neu',
            currentDatabaseValue: 'Anderer'
          }
        ]
      }
    });

    const apiError = ApiError.fromUnknown(axiosError);

    expect(apiError.status).toBe(409);
    expect(apiError.code).toBe('Hydrant.ConcurrencyConflict');
    expect(apiError.kind).toBe('concurrency_conflict');
    expect(apiError.errorType).toBe('ConcurrencyConflict');
    expect(apiError.concurrencyDetails?.currentRowVersionBase64).toBe('AAAAAAAAB9E=');
    expect(apiError.isRetryable).toBe(false);

    const legacy = extractApiError(axiosError);
    expect(legacy.code).toBe('Hydrant.ConcurrencyConflict');
    expect(legacy.type).toBe('ConcurrencyConflict');
  });

  it('normalisiert RFC-9457-ProblemDetails inklusive Validierungsfehlern und TraceId', () => {
    const axiosError = createAxiosResponseError(422, {
      type: 'https://hydrantmanager.local/errors/validation',
      title: 'Validierung fehlgeschlagen',
      status: 422,
      detail: 'Bitte Pflichtfelder pruefen.',
      instance: '/api/v1/hydrants',
      traceId: 'abcdef0123456789abcdef0123456789',
      errors: {
        Number: ['Hydrantennummer fehlt.']
      }
    });

    const apiError = ApiError.fromUnknown(axiosError);

    expect(apiError.status).toBe(422);
    expect(apiError.kind).toBe('validation');
    expect(apiError.title).toBe('Validierung fehlgeschlagen');
    expect(apiError.detail).toBe('Bitte Pflichtfelder pruefen.');
    expect(apiError.message).toBe('Bitte Pflichtfelder pruefen.');
    expect(apiError.instance).toBe('/api/v1/hydrants');
    expect(apiError.traceId).toBe('abcdef0123456789abcdef0123456789');
    expect(apiError.validationErrors).toEqual({
      Number: ['Hydrantennummer fehlt.']
    });
    expect(apiError.problemDetails?.title).toBe('Validierung fehlgeschlagen');
  });

  it('normalisiert Passkey-Fehler im Format { error } sowie Timeouts, Abbrueche und Netzwerkfehler', () => {
    const passkeyError = ApiError.fromUnknown(
      createAxiosResponseError(401, { error: 'Passkey-Anmeldung fehlgeschlagen.' })
    );
    expect(passkeyError.status).toBe(401);
    expect(passkeyError.kind).toBe('unauthorized');
    expect(passkeyError.message).toBe('Passkey-Anmeldung fehlgeschlagen.');

    const timeoutAxiosError = new AxiosError('timeout of 100ms exceeded', AxiosError.ECONNABORTED, {
      headers: new AxiosHeaders()
    });
    const timeoutError = ApiError.fromUnknown(timeoutAxiosError);
    expect(timeoutError.isTimeout).toBe(true);
    expect(timeoutError.kind).toBe('timeout');
    expect(timeoutError.isRetryable).toBe(true);

    const abortedError = ApiError.fromUnknown(
      new DOMException('The operation was aborted', 'AbortError')
    );
    expect(abortedError.isAborted).toBe(true);
    expect(abortedError.kind).toBe('aborted');
    expect(abortedError.isRetryable).toBe(false);

    const networkError = ApiError.fromUnknown(
      new AxiosError('Network Error', AxiosError.ERR_NETWORK, { headers: new AxiosHeaders() })
    );
    expect(networkError.isNetworkError).toBe(true);
    expect(networkError.kind).toBe('network');
    expect(networkError.isRetryable).toBe(true);
  });

  it('validiert ConcurrencyDetails-Eintraege und verwirft fehlerhafte Konfliktlisten', () => {
    const invalidConflictError = ApiError.fromUnknown(
      createAxiosResponseError(409, {
        title: 'Konflikt',
        status: 409,
        concurrencyDetails: {
          entityId: 'hyd-1',
          currentRowVersionBase64: 'RV1',
          conflicts: [{ fieldName: 42 }]
        }
      })
    );

    expect(invalidConflictError.concurrencyDetails).toBeUndefined();
    expect(invalidConflictError.kind).toBe('conflict');

    const validConflictError = ApiError.fromUnknown(
      createAxiosResponseError(409, {
        title: 'Konflikt',
        status: 409,
        concurrencyDetails: {
          entityId: 'hyd-1',
          currentRowVersionBase64: 'RV2',
          conflicts: [
            {
              fieldName: 'Street',
              baseValue: 'Alt',
              incomingValue: 123,
              currentDatabaseValue: null
            }
          ]
        }
      })
    );

    expect(validConflictError.kind).toBe('concurrency_conflict');
    expect(validConflictError.concurrencyDetails).toEqual({
      entityId: 'hyd-1',
      currentRowVersionBase64: 'RV2',
      conflicts: [
        {
          fieldName: 'Street',
          baseValue: 'Alt',
          incomingValue: null,
          currentDatabaseValue: null
        }
      ]
    });
  });
});
