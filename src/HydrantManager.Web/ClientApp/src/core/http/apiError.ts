import { AxiosError } from 'axios';

export interface FieldConflict {
  fieldName: string;
  baseValue: string | null;
  incomingValue: string | null;
  currentDatabaseValue: string | null;
}

export interface ConcurrencyConflict {
  entityId: string;
  currentRowVersionBase64: string;
  conflicts: FieldConflict[];
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  code?: string;
  errors?: Record<string, string[]>;
  [extensionKey: string]: unknown;
}

export interface ApiErrorPayload {
  code: string;
  message: string;
  type: string;
  validationErrors?: Record<string, string[]>;
  concurrencyDetails?: ConcurrencyConflict;
}

export type ApiErrorKind =
  | 'validation'
  | 'not_found'
  | 'conflict'
  | 'concurrency_conflict'
  | 'forbidden'
  | 'unauthorized'
  | 'timeout'
  | 'aborted'
  | 'network'
  | 'server'
  | 'failure';

export interface ApiErrorInit {
  status: number;
  code: string;
  message: string;
  kind: ApiErrorKind;
  errorType: string;
  title?: string;
  detail?: string;
  instance?: string;
  traceId?: string;
  validationErrors?: Record<string, string[]>;
  concurrencyDetails?: ConcurrencyConflict;
  problemDetails?: ProblemDetails;
  isRetryable: boolean;
  isTimeout: boolean;
  isAborted: boolean;
  isNetworkError: boolean;
  cause?: unknown;
}

interface RawDomainErrorBody {
  code?: unknown;
  message?: unknown;
  type?: unknown;
  validationErrors?: unknown;
  concurrencyDetails?: unknown;
  traceId?: unknown;
}

interface RawPasskeyErrorBody {
  error?: unknown;
}

const NUMERIC_ERROR_TYPE_MAP: Record<number, { errorType: string; kind: ApiErrorKind }> = {
  0: { errorType: 'Failure', kind: 'failure' },
  1: { errorType: 'Validation', kind: 'validation' },
  2: { errorType: 'NotFound', kind: 'not_found' },
  3: { errorType: 'Conflict', kind: 'conflict' },
  4: { errorType: 'ConcurrencyConflict', kind: 'concurrency_conflict' },
  5: { errorType: 'Forbidden', kind: 'forbidden' },
  6: { errorType: 'Unauthorized', kind: 'unauthorized' }
};

const STRING_ERROR_TYPE_MAP: Record<string, { errorType: string; kind: ApiErrorKind }> = {
  failure: { errorType: 'Failure', kind: 'failure' },
  validation: { errorType: 'Validation', kind: 'validation' },
  notfound: { errorType: 'NotFound', kind: 'not_found' },
  conflict: { errorType: 'Conflict', kind: 'conflict' },
  concurrencyconflict: { errorType: 'ConcurrencyConflict', kind: 'concurrency_conflict' },
  forbidden: { errorType: 'Forbidden', kind: 'forbidden' },
  unauthorized: { errorType: 'Unauthorized', kind: 'unauthorized' }
};

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function toValidationErrors(value: unknown): Record<string, string[]> | undefined {
  if (!isRecord(value)) {
    return undefined;
  }

  const normalized: Record<string, string[]> = {};
  for (const [field, messages] of Object.entries(value)) {
    if (Array.isArray(messages)) {
      const stringMessages = messages.filter((item): item is string => typeof item === 'string');
      if (stringMessages.length > 0) {
        normalized[field] = stringMessages;
      }
    }
  }

  return Object.keys(normalized).length > 0 ? normalized : undefined;
}

function toFieldConflict(entry: unknown): FieldConflict | undefined {
  if (!isRecord(entry) || typeof entry.fieldName !== 'string') {
    return undefined;
  }

  return {
    fieldName: entry.fieldName,
    baseValue: typeof entry.baseValue === 'string' ? entry.baseValue : null,
    incomingValue: typeof entry.incomingValue === 'string' ? entry.incomingValue : null,
    currentDatabaseValue:
      typeof entry.currentDatabaseValue === 'string' ? entry.currentDatabaseValue : null
  };
}

function toConcurrencyConflict(value: unknown): ConcurrencyConflict | undefined {
  if (!isRecord(value)) {
    return undefined;
  }

  if (
    typeof value.entityId !== 'string' ||
    typeof value.currentRowVersionBase64 !== 'string' ||
    !Array.isArray(value.conflicts)
  ) {
    return undefined;
  }

  const conflicts: FieldConflict[] = [];
  for (const entry of value.conflicts) {
    const conflict = toFieldConflict(entry);
    if (!conflict) {
      return undefined;
    }
    conflicts.push(conflict);
  }

  return {
    entityId: value.entityId,
    currentRowVersionBase64: value.currentRowVersionBase64,
    conflicts
  };
}

function classifyHttpStatus(
  status: number,
  hasConcurrencyDetails: boolean
): { kind: ApiErrorKind; errorType: string } {
  if (hasConcurrencyDetails) {
    return { kind: 'concurrency_conflict', errorType: 'ConcurrencyConflict' };
  }
  if (status === 400 || status === 422) {
    return { kind: 'validation', errorType: 'Validation' };
  }
  if (status === 401) {
    return { kind: 'unauthorized', errorType: 'Unauthorized' };
  }
  if (status === 403) {
    return { kind: 'forbidden', errorType: 'Forbidden' };
  }
  if (status === 404) {
    return { kind: 'not_found', errorType: 'NotFound' };
  }
  if (status === 409) {
    return { kind: 'conflict', errorType: 'Conflict' };
  }
  if (status >= 500) {
    return { kind: 'server', errorType: 'Failure' };
  }
  return { kind: 'failure', errorType: 'Failure' };
}

function defaultMessageForStatus(status: number): string {
  switch (status) {
    case 400:
    case 422:
      return 'Die Anfrage enthält ungültige Eingabedaten.';
    case 401:
      return 'Anmeldung erforderlich oder Sitzung abgelaufen.';
    case 403:
      return 'Keine Berechtigung für diese Aktion.';
    case 404:
      return 'Der angeforderte Eintrag wurde nicht gefunden.';
    case 409:
      return 'Bearbeitungskonflikt: Der Datensatz wurde zwischenzeitlich geändert.';
    default:
      return status >= 500
        ? 'Ein unerwarteter Serverfehler ist aufgetreten.'
        : 'Die Anfrage konnte nicht verarbeitet werden.';
  }
}

export interface ApiErrorNormalizationContext {
  traceId?: string;
  timedOut?: boolean;
}

/**
 * Einheitliche Fehlerklasse fuer HTTP-, ProblemDetails-, Domain-Error- und Passkey-Antworten.
 */
export class ApiError extends Error {
  public readonly status: number;
  public readonly code: string;
  public readonly kind: ApiErrorKind;
  public readonly errorType: string;
  public readonly title?: string;
  public readonly detail?: string;
  public readonly instance?: string;
  public readonly traceId?: string;
  public readonly validationErrors?: Record<string, string[]>;
  public readonly concurrencyDetails?: ConcurrencyConflict;
  public readonly problemDetails?: ProblemDetails;
  public readonly isRetryable: boolean;
  public readonly isTimeout: boolean;
  public readonly isAborted: boolean;
  public readonly isNetworkError: boolean;

  public constructor(init: ApiErrorInit) {
    super(init.message, { cause: init.cause });
    this.name = 'ApiError';
    this.status = init.status;
    this.code = init.code;
    this.kind = init.kind;
    this.errorType = init.errorType;
    this.title = init.title;
    this.detail = init.detail;
    this.instance = init.instance;
    this.traceId = init.traceId;
    this.validationErrors = init.validationErrors;
    this.concurrencyDetails = init.concurrencyDetails;
    this.problemDetails = init.problemDetails;
    this.isRetryable = init.isRetryable;
    this.isTimeout = init.isTimeout;
    this.isAborted = init.isAborted;
    this.isNetworkError = init.isNetworkError;
  }

  public toPayload(): ApiErrorPayload {
    return {
      code: this.code,
      message: this.message,
      type: this.errorType,
      validationErrors: this.validationErrors,
      concurrencyDetails: this.concurrencyDetails
    };
  }

  public static fromUnknown(
    error: unknown,
    context: ApiErrorNormalizationContext | string = {}
  ): ApiError {
    if (error instanceof ApiError) {
      return error;
    }

    const normalizedContext: ApiErrorNormalizationContext =
      typeof context === 'string' ? { traceId: context } : context;

    if (
      normalizedContext.timedOut ||
      (error instanceof DOMException && error.name === 'TimeoutError')
    ) {
      return new ApiError({
        status: 408,
        code: 'Request.Timeout',
        message: 'Zeitüberschreitung bei der Serveranfrage.',
        kind: 'timeout',
        errorType: 'Timeout',
        traceId: normalizedContext.traceId,
        isRetryable: true,
        isTimeout: true,
        isAborted: false,
        isNetworkError: false,
        cause: error
      });
    }

    if (error instanceof DOMException && error.name === 'AbortError') {
      return new ApiError({
        status: 0,
        code: 'Request.Aborted',
        message: 'Die Anfrage wurde abgebrochen.',
        kind: 'aborted',
        errorType: 'Aborted',
        traceId: normalizedContext.traceId,
        isRetryable: false,
        isTimeout: false,
        isAborted: true,
        isNetworkError: false,
        cause: error
      });
    }

    if (error instanceof AxiosError) {
      if (error.code === AxiosError.ECONNABORTED || error.code === AxiosError.ETIMEDOUT) {
        return new ApiError({
          status: 408,
          code: 'Request.Timeout',
          message: 'Zeitüberschreitung bei der Serveranfrage.',
          kind: 'timeout',
          errorType: 'Timeout',
          traceId: normalizedContext.traceId,
          isRetryable: true,
          isTimeout: true,
          isAborted: false,
          isNetworkError: false,
          cause: error
        });
      }

      if (error.code === AxiosError.ERR_CANCELED) {
        return new ApiError({
          status: 0,
          code: 'Request.Aborted',
          message: 'Die Anfrage wurde abgebrochen.',
          kind: 'aborted',
          errorType: 'Aborted',
          traceId: normalizedContext.traceId,
          isRetryable: false,
          isTimeout: false,
          isAborted: true,
          isNetworkError: false,
          cause: error
        });
      }

      if (!error.response) {
        return new ApiError({
          status: 0,
          code: 'Network.Error',
          message: error.message || 'Netzwerkfehler bei der Serverkommunikation.',
          kind: 'network',
          errorType: 'Network',
          traceId: normalizedContext.traceId,
          isRetryable: true,
          isTimeout: false,
          isAborted: false,
          isNetworkError: true,
          cause: error
        });
      }

      return ApiError.fromHttpResponse(
        error.response.status,
        error.response.data,
        normalizedContext.traceId,
        error
      );
    }

    return new ApiError({
      status: 0,
      code: 'Network.Error',
      message: error instanceof Error ? error.message : 'Unbekannter Netzwerkfehler.',
      kind: 'failure',
      errorType: 'Failure',
      traceId: normalizedContext.traceId,
      isRetryable: false,
      isTimeout: false,
      isAborted: false,
      isNetworkError: false,
      cause: error
    });
  }

  private static fromHttpResponse(
    status: number,
    data: unknown,
    responseTraceId: string | undefined,
    cause: unknown
  ): ApiError {
    if (isRecord(data)) {
      const domainBody = data as RawDomainErrorBody;
      const problemBody = data as ProblemDetails;
      const passkeyBody = data as RawPasskeyErrorBody;

      const concurrencyDetails = toConcurrencyConflict(domainBody.concurrencyDetails);
      const validationErrors =
        toValidationErrors(domainBody.validationErrors) ?? toValidationErrors(problemBody.errors);
      const traceId =
        typeof problemBody.traceId === 'string'
          ? problemBody.traceId
          : typeof domainBody.traceId === 'string'
            ? domainBody.traceId
            : responseTraceId;

      // 1. Domain Error Shape ({ code, message, type: number | string, ... })
      if (typeof domainBody.code === 'string' && typeof domainBody.message === 'string') {
        let mappedType = classifyHttpStatus(status, concurrencyDetails !== undefined);
        if (typeof domainBody.type === 'number' && NUMERIC_ERROR_TYPE_MAP[domainBody.type]) {
          mappedType = NUMERIC_ERROR_TYPE_MAP[domainBody.type];
        } else if (typeof domainBody.type === 'string') {
          const normalizedKey = domainBody.type.trim().toLowerCase();
          if (STRING_ERROR_TYPE_MAP[normalizedKey]) {
            mappedType = STRING_ERROR_TYPE_MAP[normalizedKey];
          }
        }

        return new ApiError({
          status,
          code: domainBody.code,
          message: domainBody.message,
          kind: mappedType.kind,
          errorType: mappedType.errorType,
          traceId,
          validationErrors,
          concurrencyDetails,
          isRetryable: status >= 500 || status === 429,
          isTimeout: false,
          isAborted: false,
          isNetworkError: false,
          cause
        });
      }

      // 2. RFC 9457 ProblemDetails ({ title, detail, status, type, instance, errors, ... })
      if (
        typeof problemBody.title === 'string' ||
        typeof problemBody.detail === 'string' ||
        validationErrors !== undefined
      ) {
        const effectiveStatus =
          typeof problemBody.status === 'number' ? problemBody.status : status;
        const classified = classifyHttpStatus(effectiveStatus, concurrencyDetails !== undefined);
        const message =
          (typeof problemBody.detail === 'string' && problemBody.detail.trim()) ||
          (typeof problemBody.title === 'string' && problemBody.title.trim()) ||
          defaultMessageForStatus(effectiveStatus);

        return new ApiError({
          status: effectiveStatus,
          code:
            typeof problemBody.code === 'string' && problemBody.code.trim()
              ? problemBody.code
              : `Http.${effectiveStatus}`,
          message,
          kind: classified.kind,
          errorType: classified.errorType,
          title: typeof problemBody.title === 'string' ? problemBody.title : undefined,
          detail: typeof problemBody.detail === 'string' ? problemBody.detail : undefined,
          instance: typeof problemBody.instance === 'string' ? problemBody.instance : undefined,
          traceId,
          validationErrors,
          concurrencyDetails,
          problemDetails: problemBody,
          isRetryable: effectiveStatus >= 500 || effectiveStatus === 429,
          isTimeout: false,
          isAborted: false,
          isNetworkError: false,
          cause
        });
      }

      // 3. Passkey / MVC Error Shape ({ error: string })
      if (typeof passkeyBody.error === 'string' && passkeyBody.error.trim()) {
        const classified = classifyHttpStatus(status, false);
        return new ApiError({
          status,
          code: `Http.${status}`,
          message: passkeyBody.error,
          kind: classified.kind,
          errorType: classified.errorType,
          traceId,
          isRetryable: status >= 500 || status === 429,
          isTimeout: false,
          isAborted: false,
          isNetworkError: false,
          cause
        });
      }
    }

    const classified = classifyHttpStatus(status, false);
    return new ApiError({
      status,
      code: `Http.${status || 500}`,
      message: defaultMessageForStatus(status),
      kind: classified.kind,
      errorType: classified.errorType,
      traceId: responseTraceId,
      isRetryable: status >= 500 || status === 429,
      isTimeout: false,
      isAborted: false,
      isNetworkError: false,
      cause
    });
  }
}

export function extractApiError(error: unknown): ApiErrorPayload {
  return ApiError.fromUnknown(error).toPayload();
}
