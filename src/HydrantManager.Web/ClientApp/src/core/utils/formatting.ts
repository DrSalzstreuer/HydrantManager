export type QueryParamPrimitive = string | number | boolean;
export type QueryParamValue =
  QueryParamPrimitive | readonly QueryParamPrimitive[] | null | undefined;

export function getDocumentLocale(fallback = 'de-DE'): string {
  if (typeof document !== 'undefined' && document.documentElement?.lang) {
    const lang = document.documentElement.lang.trim();
    if (lang.length > 0) {
      return lang;
    }
  }
  return fallback;
}

function toValidDate(value: Date | string | number | null | undefined): Date | null {
  if (value === null || value === undefined || value === '') {
    return null;
  }

  const parsed = value instanceof Date ? value : new Date(value);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

export function formatDateTime(
  value: Date | string | number | null | undefined,
  options: Intl.DateTimeFormatOptions = {
    dateStyle: 'medium',
    timeStyle: 'short'
  },
  locale = getDocumentLocale()
): string {
  const date = toValidDate(value);
  if (!date) {
    return '';
  }

  return new Intl.DateTimeFormat(locale, options).format(date);
}

export function formatDate(
  value: Date | string | number | null | undefined,
  options: Intl.DateTimeFormatOptions = {
    dateStyle: 'medium'
  },
  locale = getDocumentLocale()
): string {
  const date = toValidDate(value);
  if (!date) {
    return '';
  }

  return new Intl.DateTimeFormat(locale, options).format(date);
}

export function formatNumber(
  value: number | null | undefined,
  options?: Intl.NumberFormatOptions,
  locale = getDocumentLocale()
): string {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return '';
  }

  return new Intl.NumberFormat(locale, options).format(value);
}

export function buildUrlWithQuery(
  basePath: string,
  params?: Record<string, QueryParamValue>
): string {
  if (!params) {
    return basePath;
  }

  const searchParams = new URLSearchParams();
  for (const [key, rawValue] of Object.entries(params)) {
    if (rawValue === undefined || rawValue === null) {
      continue;
    }

    if (Array.isArray(rawValue)) {
      for (const item of rawValue) {
        searchParams.append(key, String(item));
      }
    } else {
      searchParams.set(key, String(rawValue));
    }
  }

  const serialized = searchParams.toString();
  if (!serialized) {
    return basePath;
  }

  const separator = basePath.includes('?') ? '&' : '?';
  return `${basePath}${separator}${serialized}`;
}
