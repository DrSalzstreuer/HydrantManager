import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  buildUrlWithQuery,
  collectValidationErrors,
  createTraceParent,
  extractTraceId,
  formatDate,
  formatDateTime,
  formatNumber,
  generateUuidV7,
  getDocumentLocale,
  isNonEmptyString,
  isValidCoordinates,
  isValidEmail,
  isValidUuid,
  TypedStorage
} from './index';

describe('UUIDv7-Hilfsfunktionen', () => {
  it('erzeugt gueltige RFC-9562-UUIDv7-Werte mit korrekter Version und Variante', () => {
    const first = generateUuidV7();
    const second = generateUuidV7();

    expect(isValidUuid(first)).toBe(true);
    expect(isValidUuid(second)).toBe(true);
    expect(first).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
    expect(second).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
    expect(first).not.toBe(second);
    expect(first < second).toBe(true);
  });

  it('erkennt gueltige und ungueltige UUID-Zeichenketten korrekt', () => {
    expect(isValidUuid('01936a1b-7c2d-7e3f-8a1b-2c3d4e5f6a7b')).toBe(true);
    expect(isValidUuid('nicht-eine-uuid')).toBe(false);
    expect(isValidUuid('')).toBe(false);
  });
});

describe('W3C Trace-Context-Hilfsfunktionen', () => {
  it('erstellt einen gueltigen W3C-traceparent-Header und extrahiert die Trace-ID', () => {
    const traceParent = createTraceParent();

    expect(traceParent).toMatch(/^00-[0-9a-f]{32}-[0-9a-f]{16}-0[01]$/);
    const extracted = extractTraceId(traceParent);
    expect(extracted).toBe(traceParent.split('-')[1]);
  });

  it('weist ungueltige oder genullte traceparent-Werte ab', () => {
    expect(extractTraceId('00-00000000000000000000000000000000-1234567890abcdef-01')).toBeNull();
    expect(extractTraceId('ungueltig')).toBeNull();
    expect(extractTraceId(null)).toBeNull();
  });
});

describe('Formatierungs- und URL-Hilfsfunktionen', () => {
  afterEach(() => {
    document.documentElement.lang = '';
  });

  it('formatiert Datum, Zeit und Zahlen gebietsschemaabhaengig', () => {
    const sampleDate = new Date('2026-05-14T10:30:00Z');

    const formattedNumber = formatNumber(1234.5, { minimumFractionDigits: 1 }, 'de-DE');
    const formattedDate = formatDate(sampleDate, undefined, 'de-DE');
    const formattedDateTime = formatDateTime(sampleDate, undefined, 'de-DE');

    expect(formattedNumber).toContain('1.234,5');
    expect(formattedDate).toMatch(/14\.0?5\.2026/);
    expect(formattedDateTime).toMatch(/14\.0?5\.2026/);
  });

  it('baut URLs mit Query-Parametern unter Auslassung leerer Werte', () => {
    const url = buildUrlWithQuery('/api/hydrants/map-points', {
      onlyMineToday: true,
      status: undefined,
      search: null,
      district: 'Nord 1'
    });

    expect(url).toBe('/api/hydrants/map-points?onlyMineToday=true&district=Nord+1');

    const appended = buildUrlWithQuery('/api/hydrants?active=1', { page: 2 });
    expect(appended).toBe('/api/hydrants?active=1&page=2');
  });

  it('normalisiert Unterstrich-Gebietsschemata und faellt bei ungueltigem html-lang sicher auf de-DE zurueck', () => {
    document.documentElement.lang = 'de_DE';
    expect(getDocumentLocale()).toBe('de-DE');
    expect(formatNumber(1234.5, { minimumFractionDigits: 1 })).toContain('1.234,5');

    document.documentElement.lang = 'ungueltig_locale_!!!';
    expect(getDocumentLocale()).toBe('de-DE');
    expect(formatNumber(1234.5, { minimumFractionDigits: 1 })).toContain('1.234,5');
    expect(formatDate(new Date('2026-05-14T10:30:00Z'))).toMatch(/14\.0?5\.2026/);

    expect(formatNumber(10, undefined, 'de_DE')).toBe('10');
    expect(formatNumber(10, undefined, 'ungueltig!!!')).toBe('10');
  });
});

describe('TypedStorage-Wrapper', () => {
  it('speichert, liest und entfernt typisierte Werte sicher im Storage', () => {
    const storage = new TypedStorage<{ theme: string; zoom: number }>(
      'hm:test:prefs',
      window.localStorage
    );

    expect(storage.get()).toBeNull();
    expect(storage.set({ theme: 'dark', zoom: 14 })).toBe(true);
    expect(storage.get()).toEqual({ theme: 'dark', zoom: 14 });
    expect(storage.remove()).toBe(true);
    expect(storage.get()).toBeNull();
  });

  it('faengt Storage-Fehler und defektes JSON sauber ab', () => {
    const brokenStorage: Storage = {
      length: 0,
      clear: vi.fn(),
      key: vi.fn(() => null),
      getItem: vi.fn(() => '{ungueltiges-json'),
      setItem: vi.fn(() => {
        throw new DOMException('Quota exceeded', 'QuotaExceededError');
      }),
      removeItem: vi.fn()
    };

    const storage = new TypedStorage<{ count: number }>('hm:broken', brokenStorage);

    expect(storage.get()).toBeNull();
    expect(storage.getOrDefault({ count: 5 })).toEqual({ count: 5 });
    expect(storage.set({ count: 1 })).toBe(false);
  });
});

describe('Validierungs-Hilfsfunktionen', () => {
  it('prueft Strings, E-Mail-Adressen und Geo-Koordinaten zuverlaessig', () => {
    expect(isNonEmptyString('  Hydrant 01  ')).toBe(true);
    expect(isNonEmptyString('   ')).toBe(false);
    expect(isNonEmptyString(null)).toBe(false);

    expect(isValidEmail('einsatz@feuerwehr.de')).toBe(true);
    expect(isValidEmail('ungueltig@')).toBe(false);

    expect(isValidCoordinates(52.520008, 13.404954)).toBe(true);
    expect(isValidCoordinates(91, 13.4)).toBe(false);
    expect(isValidCoordinates(52.5, Number.NaN)).toBe(false);
  });

  it('sammelt Validierungsfehler je Feld ohne leere Eintraege', () => {
    const errors = collectValidationErrors({
      number: ['Nummer ist erforderlich.', null, '  '],
      street: [undefined]
    });

    expect(errors).toEqual({
      number: ['Nummer ist erforderlich.']
    });
  });
});
