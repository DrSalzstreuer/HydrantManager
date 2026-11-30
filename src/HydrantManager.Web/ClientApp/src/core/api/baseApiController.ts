import { ApiError, httpClient, type HttpClient, type HttpRequestConfig } from '@core/http';
import { stripUndefinedFields } from './mergePatch';
import {
  toDataSourceQueryParams,
  type DataSourceRequest,
  type DataSourceResult
} from './telerikDataSource';

export type ApiRequestOptions = HttpRequestConfig;

export interface ConcurrencyRequestOptions extends ApiRequestOptions {
  expectedRowVersion?: string;
}

export interface DataSourceQueryOptions extends ApiRequestOptions {
  method?: 'POST' | 'GET';
}

function formatIfMatchTag(rowVersion: string): string {
  const trimmed = rowVersion.trim();
  if (trimmed === '*' || (trimmed.startsWith('"') && trimmed.endsWith('"'))) {
    return trimmed;
  }
  if (trimmed.startsWith('W/"') && trimmed.endsWith('"')) {
    return trimmed;
  }
  return `"${trimmed}"`;
}

function hasDataSourceErrors(errors: unknown): boolean {
  if (errors === null || errors === undefined || errors === false) {
    return false;
  }
  if (typeof errors === 'string') {
    return errors.trim().length > 0;
  }
  if (Array.isArray(errors)) {
    return errors.length > 0;
  }
  if (typeof errors === 'object') {
    return Object.keys(errors).length > 0;
  }
  return true;
}

/**
 * Abstrakte Basisklasse fuer typsichere Feature-API-Controller inkl. RFC-7396-PATCH,
 * If-Match-Concurrency-Steuerung und Telerik-DataSource-Abfragen.
 */
export abstract class BaseApiController {
  protected readonly basePath: string;
  protected readonly http: HttpClient;

  protected constructor(basePath: string, client: HttpClient = httpClient) {
    this.basePath = basePath.replace(/\/+$/, '');
    this.http = client;
  }

  protected buildPath(...segments: Array<string | number>): string {
    const encodedSegments = segments
      .map((segment) => String(segment).replace(/^\/+|\/+$/g, ''))
      .filter((segment) => segment.length > 0)
      .map((segment) => encodeURIComponent(segment));

    if (encodedSegments.length === 0) {
      return this.basePath || '/';
    }

    return `${this.basePath}/${encodedSegments.join('/')}`;
  }

  protected resolvePath(subPath?: string): string {
    if (!subPath) {
      return this.basePath || '/';
    }

    if (this.basePath && (subPath === this.basePath || subPath.startsWith(`${this.basePath}/`))) {
      return subPath;
    }

    const cleanedSubPath = subPath.replace(/^\/+/, '');
    if (!cleanedSubPath) {
      return this.basePath || '/';
    }

    return `${this.basePath}/${cleanedSubPath}`;
  }

  protected withIfMatch(rowVersion?: string, config: ApiRequestOptions = {}): ApiRequestOptions {
    if (!rowVersion || !rowVersion.trim()) {
      return config;
    }

    return {
      ...config,
      ifMatch: formatIfMatchTag(rowVersion)
    };
  }

  protected get<TResponse>(subPath?: string, config?: ApiRequestOptions): Promise<TResponse> {
    return this.http.get<TResponse>(this.resolvePath(subPath), config);
  }

  protected post<TResponse, TBody = unknown>(
    subPath: string,
    body?: TBody,
    config?: ApiRequestOptions
  ): Promise<TResponse> {
    return this.http.post<TResponse, TBody>(this.resolvePath(subPath), body, config);
  }

  protected put<TResponse, TBody = unknown>(
    subPath: string,
    body: TBody,
    config?: ApiRequestOptions
  ): Promise<TResponse> {
    return this.http.put<TResponse, TBody>(this.resolvePath(subPath), body, config);
  }

  protected patchMerge<TResponse, TPatch extends object = Record<string, unknown>>(
    subPath: string,
    patch: TPatch,
    config: ConcurrencyRequestOptions = {}
  ): Promise<TResponse> {
    const { expectedRowVersion, ...restConfig } = config;
    const withVersion = this.withIfMatch(expectedRowVersion ?? restConfig.ifMatch, restConfig);
    const cleanedPatch = stripUndefinedFields(patch);

    return this.http.patch<TResponse, Record<string, unknown>>(
      this.resolvePath(subPath),
      cleanedPatch,
      {
        ...withVersion,
        headers: {
          ...withVersion.headers,
          'Content-Type': 'application/merge-patch+json'
        }
      }
    );
  }

  protected delete<TResponse = void>(
    subPath: string,
    config: ConcurrencyRequestOptions = {}
  ): Promise<TResponse> {
    const { expectedRowVersion, ...restConfig } = config;
    const withVersion = this.withIfMatch(expectedRowVersion ?? restConfig.ifMatch, restConfig);
    return this.http.delete<TResponse>(this.resolvePath(subPath), withVersion);
  }

  protected async queryDataSource<TItem>(
    subPath: string,
    request: DataSourceRequest,
    config: DataSourceQueryOptions = {}
  ): Promise<DataSourceResult<TItem>> {
    const { method = 'POST', ...requestConfig } = config;
    const targetUrl = this.resolvePath(subPath);

    const result =
      method === 'GET'
        ? await this.http.get<DataSourceResult<TItem>>(targetUrl, {
            ...requestConfig,
            params: {
              ...requestConfig.params,
              ...toDataSourceQueryParams(request)
            }
          })
        : await this.http.post<DataSourceResult<TItem>, DataSourceRequest>(
            targetUrl,
            request,
            requestConfig
          );

    if (hasDataSourceErrors(result.errors)) {
      const errorMessage =
        typeof result.errors === 'string' ? result.errors : 'Fehler bei der DataSource-Abfrage.';
      throw new ApiError({
        status: 400,
        code: 'DataSource.QueryError',
        message: errorMessage,
        kind: 'validation',
        errorType: 'Validation',
        isRetryable: false,
        isTimeout: false,
        isAborted: false,
        isNetworkError: false
      });
    }

    return result;
  }
}
