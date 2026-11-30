import axios, { AxiosHeaders, type AxiosInstance, type AxiosResponse } from 'axios';
import { readAntiForgeryToken } from '@core/dom';
import {
  createTraceParent,
  extractTraceId,
  generateUuidV7,
  type QueryParamValue
} from '@core/utils';
import type { UiNotification } from '@shared/notifications';
import { ApiError } from './apiError';

export type HttpMethod = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';

export interface HttpRequestConfig {
  params?: Record<string, QueryParamValue>;
  headers?: Record<string, string>;
  timeoutMs?: number;
  signal?: AbortSignal;
  idempotencyKey?: string | boolean;
  ifMatch?: string;
  skipAntiForgery?: boolean;
  suppressErrorNotification?: boolean;
  responseType?: 'json' | 'text' | 'blob' | 'arraybuffer';
}

export interface HttpRequestPayload<TBody = unknown> extends HttpRequestConfig {
  method: HttpMethod;
  url: string;
  data?: TBody;
}

export interface HttpResponse<TData> {
  data: TData;
  status: number;
  headers: Record<string, string>;
  traceId: string | null;
  idempotentReplayed: boolean;
}

export interface HttpClientOptions {
  baseURL?: string;
  timeoutMs?: number;
  getAntiForgeryToken?: () => string | null;
  getAccessToken?: () => string | null;
  getDiagnosticConsent?: () => boolean;
  onNotification?: (notification: UiNotification) => void;
  generateIdempotencyKey?: () => string;
  generateTraceParent?: () => string;
  autoIdempotencyMethods?: ReadonlyArray<HttpMethod>;
}

const DEFAULT_TIMEOUT_MS = 15_000;
const DEFAULT_IDEMPOTENCY_METHODS: ReadonlyArray<HttpMethod> = ['POST', 'PUT', 'PATCH'];

interface MergedSignalHandle {
  signal: AbortSignal;
  didTimeout: () => boolean;
  cleanup: () => void;
}

function createMergedAbortSignal(
  callerSignal: AbortSignal | undefined,
  timeoutMs: number
): MergedSignalHandle {
  const timeoutController = new AbortController();
  let timedOut = false;

  const timerId =
    timeoutMs > 0
      ? setTimeout(() => {
          timedOut = true;
          timeoutController.abort();
        }, timeoutMs)
      : undefined;

  if (!callerSignal) {
    return {
      signal: timeoutController.signal,
      didTimeout: () => timedOut,
      cleanup: () => {
        if (timerId !== undefined) {
          clearTimeout(timerId);
        }
      }
    };
  }

  if (typeof AbortSignal.any === 'function') {
    const combined = AbortSignal.any([callerSignal, timeoutController.signal]);
    return {
      signal: combined,
      didTimeout: () => timedOut && !callerSignal.aborted,
      cleanup: () => {
        if (timerId !== undefined) {
          clearTimeout(timerId);
        }
      }
    };
  }

  const fallbackController = new AbortController();
  const forwardCallerAbort = (): void => {
    fallbackController.abort(callerSignal.reason);
  };
  const forwardTimeoutAbort = (): void => {
    fallbackController.abort();
  };

  if (callerSignal.aborted) {
    fallbackController.abort(callerSignal.reason);
  } else {
    callerSignal.addEventListener('abort', forwardCallerAbort, { once: true });
    timeoutController.signal.addEventListener('abort', forwardTimeoutAbort, { once: true });
  }

  return {
    signal: fallbackController.signal,
    didTimeout: () => timedOut && !callerSignal.aborted,
    cleanup: () => {
      if (timerId !== undefined) {
        clearTimeout(timerId);
      }
      callerSignal.removeEventListener('abort', forwardCallerAbort);
      timeoutController.signal.removeEventListener('abort', forwardTimeoutAbort);
    }
  };
}

function normalizeResponseHeaders(rawHeaders: AxiosResponse['headers']): Record<string, string> {
  const normalized: Record<string, string> = {};
  if (!rawHeaders) {
    return normalized;
  }

  for (const [headerName, headerValue] of Object.entries(rawHeaders)) {
    if (headerValue !== undefined && headerValue !== null) {
      normalized[headerName.toLowerCase()] = String(headerValue);
    }
  }
  return normalized;
}

/**
 * Zentraler OOP-HTTP-Client auf Axios-Basis mit Timeout, AbortSignal-Merging,
 * Anti-Forgery/Bearer-Auth, Idempotency-Key (UUIDv7), W3C traceparent und Fehler-Callbacks.
 */
export class HttpClient {
  private readonly axiosInstance: AxiosInstance;
  private readonly defaultTimeoutMs: number;
  private readonly getAntiForgeryToken: () => string | null;
  private getAccessToken?: () => string | null;
  private getDiagnosticConsent?: () => boolean;
  private onNotification?: (notification: UiNotification) => void;
  private readonly generateIdempotencyKey: () => string;
  private readonly generateTraceParent: () => string;
  private readonly autoIdempotencyMethods: ReadonlySet<HttpMethod>;

  public constructor(options: HttpClientOptions = {}) {
    this.defaultTimeoutMs = options.timeoutMs ?? DEFAULT_TIMEOUT_MS;
    this.getAntiForgeryToken = options.getAntiForgeryToken ?? (() => readAntiForgeryToken());
    this.getAccessToken = options.getAccessToken;
    this.getDiagnosticConsent = options.getDiagnosticConsent;
    this.onNotification = options.onNotification;
    this.generateIdempotencyKey = options.generateIdempotencyKey ?? generateUuidV7;
    this.generateTraceParent = options.generateTraceParent ?? createTraceParent;
    this.autoIdempotencyMethods = new Set(
      options.autoIdempotencyMethods ?? DEFAULT_IDEMPOTENCY_METHODS
    );

    this.axiosInstance = axios.create({
      baseURL: options.baseURL ?? '/',
      timeout: this.defaultTimeoutMs,
      headers: {
        'X-Requested-With': 'XMLHttpRequest',
        'Content-Type': 'application/json'
      }
    });
  }

  public setNotificationHandler(handler?: (notification: UiNotification) => void): void {
    this.onNotification = handler;
  }

  public setAccessTokenProvider(provider?: () => string | null): void {
    this.getAccessToken = provider;
  }

  public setDiagnosticConsentProvider(provider?: () => boolean): void {
    this.getDiagnosticConsent = provider;
  }

  public async request<TResponse, TBody = unknown>(
    payload: HttpRequestPayload<TBody>
  ): Promise<HttpResponse<TResponse>> {
    const method = payload.method.toUpperCase() as HttpMethod;
    const headers = new AxiosHeaders(payload.headers);

    if (!headers.has('X-Requested-With')) {
      headers.set('X-Requested-With', 'XMLHttpRequest');
    }

    const accessToken = this.getAccessToken?.()?.trim();
    const hasBearerToken = Boolean(accessToken);
    if (accessToken && !headers.has('Authorization')) {
      headers.set('Authorization', `Bearer ${accessToken}`);
    }

    const shouldAttachAntiForgery =
      payload.skipAntiForgery === false || (!payload.skipAntiForgery && !hasBearerToken);
    if (shouldAttachAntiForgery && !headers.has('RequestVerificationToken')) {
      const antiForgeryToken = this.getAntiForgeryToken()?.trim();
      if (antiForgeryToken) {
        headers.set('RequestVerificationToken', antiForgeryToken);
      }
    }

    const outgoingTraceParent =
      (headers.get('traceparent') as string | undefined) ?? this.generateTraceParent();
    if (!headers.has('traceparent')) {
      headers.set('traceparent', outgoingTraceParent);
    }

    if (this.getDiagnosticConsent?.() === true && !headers.has('X-Diagnostic-Consent')) {
      headers.set('X-Diagnostic-Consent', 'true');
    }

    if (payload.ifMatch && !headers.has('If-Match')) {
      headers.set('If-Match', payload.ifMatch);
    }

    if (payload.idempotencyKey !== false && !headers.has('Idempotency-Key')) {
      if (typeof payload.idempotencyKey === 'string' && payload.idempotencyKey.trim()) {
        headers.set('Idempotency-Key', payload.idempotencyKey.trim());
      } else if (payload.idempotencyKey === true || this.autoIdempotencyMethods.has(method)) {
        headers.set('Idempotency-Key', this.generateIdempotencyKey());
      }
    }

    const effectiveTimeoutMs = payload.timeoutMs ?? this.defaultTimeoutMs;
    const signalHandle = createMergedAbortSignal(payload.signal, effectiveTimeoutMs);
    const outgoingTraceId = extractTraceId(outgoingTraceParent) ?? undefined;

    try {
      const response = await this.axiosInstance.request<TResponse>({
        url: payload.url,
        method,
        data: payload.data,
        params: payload.params,
        headers,
        timeout: effectiveTimeoutMs,
        signal: signalHandle.signal,
        responseType: payload.responseType
      });

      const responseHeaders = normalizeResponseHeaders(response.headers);
      const traceId =
        responseHeaders['x-trace-id'] ??
        extractTraceId(responseHeaders.traceparent) ??
        outgoingTraceId ??
        null;
      const idempotentReplayed =
        (responseHeaders['idempotent-replayed'] ?? '').toLowerCase() === 'true';

      return {
        data: response.data,
        status: response.status,
        headers: responseHeaders,
        traceId,
        idempotentReplayed
      };
    } catch (error) {
      const apiError = ApiError.fromUnknown(error, {
        traceId: outgoingTraceId,
        timedOut: signalHandle.didTimeout()
      });

      if (!payload.suppressErrorNotification && !apiError.isAborted && this.onNotification) {
        try {
          this.onNotification({
            severity: 'error',
            message: apiError.message,
            title: apiError.title,
            code: apiError.code,
            traceId: apiError.traceId
          });
        } catch {
          // Fehler im Benachrichtigungs-Handler darf den eigentlichen ApiError nicht ueberdecken
        }
      }

      throw apiError;
    } finally {
      signalHandle.cleanup();
    }
  }

  public async get<TResponse>(url: string, config?: HttpRequestConfig): Promise<TResponse> {
    const response = await this.request<TResponse>({ ...config, method: 'GET', url });
    return response.data;
  }

  public async post<TResponse, TBody = unknown>(
    url: string,
    body?: TBody,
    config?: HttpRequestConfig
  ): Promise<TResponse> {
    const response = await this.request<TResponse, TBody>({
      ...config,
      method: 'POST',
      url,
      data: body
    });
    return response.data;
  }

  public async put<TResponse, TBody = unknown>(
    url: string,
    body?: TBody,
    config?: HttpRequestConfig
  ): Promise<TResponse> {
    const response = await this.request<TResponse, TBody>({
      ...config,
      method: 'PUT',
      url,
      data: body
    });
    return response.data;
  }

  public async patch<TResponse, TBody = unknown>(
    url: string,
    body?: TBody,
    config?: HttpRequestConfig
  ): Promise<TResponse> {
    const response = await this.request<TResponse, TBody>({
      ...config,
      method: 'PATCH',
      url,
      data: body
    });
    return response.data;
  }

  public async delete<TResponse = void>(
    url: string,
    config?: HttpRequestConfig
  ): Promise<TResponse> {
    const response = await this.request<TResponse>({ ...config, method: 'DELETE', url });
    return response.data;
  }
}

export const httpClient = new HttpClient();
