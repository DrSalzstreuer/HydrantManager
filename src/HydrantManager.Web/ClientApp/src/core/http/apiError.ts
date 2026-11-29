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

export interface ApiErrorPayload {
  code: string;
  message: string;
  type: string;
  validationErrors?: Record<string, string[]>;
  concurrencyDetails?: ConcurrencyConflict;
}

export function extractApiError(error: unknown): ApiErrorPayload {
  if (error instanceof AxiosError && error.response?.data) {
    return error.response.data as ApiErrorPayload;
  }

  return {
    code: 'Network.Error',
    message: error instanceof Error ? error.message : 'Unbekannter Netzwerkfehler.',
    type: 'Failure'
  };
}
