export type QueryParamPrimitive = string | number | boolean;
export type QueryParamValue =
  QueryParamPrimitive | readonly QueryParamPrimitive[] | null | undefined;

const DEFAULT_LOCALE = 'de-DE';

function resolveValidLocale(candidate: string | undefined, fallback = DEFAULT_LOCALE): string {
  const trimmed = candidate?.trim();
  if (!trimmed) {
    return fallback;
  }

  const normalized = trimmed.replace(/_/g, '-');
  try {
    const canonical = Intl.getCanonicalLocales(normalized)[0];
    if (canonical && Intl.DateTimeFormat.supportedLocalesOf([canonical]).length > 0) {
      return canonical;
    }
  } catch {
    return fallback;
  }

  return fallback;
}

export function getDocumentLocale(fallback = DEFAULT_LOCALE): string {
  const safeFallback = resolveValidLocale(fallback, DEFAULT_LOCALE);
  if (typeof document !== 'undefined' && document.documentElement?.lang) {
    return resolveValidLocale(document.documentElement.lang, safeFallback);
  }
  return safeFallback;
}

function toValidDate(value: Date | string | number | null | undefined): Date | null {
  if (value === null || value === undefined || value === '') {
    return null;
  }

  const parsed = value instanceof Date ? value : new Date(value);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

function resolveLocaleArgument(locale?: string): string {
  const documentLocale = getDocumentLocale();
  return locale ? resolveValidLocale(locale, documentLocale) : documentLocale;
}

export function formatDateTime(
  value: Date | string | number | null | undefined,
  options: Intl.DateTimeFormatOptions = {
    dateStyle: 'medium',
    timeStyle: 'short'
  },
  locale?: string
): string {
  const date = toValidDate(value);
  if (!date) {
    return '';
  }

  return new Intl.DateTimeFormat(resolveLocaleArgument(locale), options).format(date);
}

export function formatDate(
  value: Date | string | number | null | undefined,
  options: Intl.DateTimeFormatOptions = {
    dateStyle: 'medium'
  },
  locale?: string
): string {
  const date = toValidDate(value);
  if (!date) {
    return '';
  }

  return new Intl.DateTimeFormat(resolveLocaleArgument(locale), options).format(date);
}

export function formatNumber(
  value: number | null | undefined,
  options?: Intl.NumberFormatOptions,
  locale?: string
): string {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return '';
  }

  return new Intl.NumberFormat(resolveLocaleArgument(locale), options).format(value);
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
