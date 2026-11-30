const TRACEPARENT_PATTERN = /^00-([0-9a-f]{32})-([0-9a-f]{16})-([0-9a-f]{2})$/i;
const ZERO_TRACE_ID = '00000000000000000000000000000000';
const ZERO_SPAN_ID = '0000000000000000';

function generateHexBytes(byteCount: number): string {
  const bytes = new Uint8Array(byteCount);
  if (
    typeof globalThis.crypto !== 'undefined' &&
    typeof globalThis.crypto.getRandomValues === 'function'
  ) {
    globalThis.crypto.getRandomValues(bytes);
  } else {
    for (let index = 0; index < bytes.length; index += 1) {
      bytes[index] = Math.floor(Math.random() * 256);
    }
  }

  // Sicherstellen, dass niemals reine Null-IDs entstehen
  let allZero = true;
  for (const byteValue of bytes) {
    if (byteValue !== 0) {
      allZero = false;
      break;
    }
  }
  if (allZero) {
    bytes[bytes.length - 1] = 1;
  }

  return Array.from(bytes, (byteValue) => byteValue.toString(16).padStart(2, '0')).join('');
}

export interface CreateTraceParentOptions {
  traceId?: string;
  sampled?: boolean;
}

/**
 * Erzeugt einen gueltigen W3C-Trace-Context-Header (`00-<traceId>-<spanId>-<flags>`).
 */
export function createTraceParent(options: CreateTraceParentOptions = {}): string {
  const normalizedTraceId =
    options.traceId && /^[0-9a-f]{32}$/i.test(options.traceId) && options.traceId !== ZERO_TRACE_ID
      ? options.traceId.toLowerCase()
      : generateHexBytes(16);
  const spanId = generateHexBytes(8);
  const flags = options.sampled === false ? '00' : '01';
  return `00-${normalizedTraceId}-${spanId}-${flags}`;
}

export function isValidTraceParent(value: string | null | undefined): value is string {
  if (typeof value !== 'string') {
    return false;
  }

  const match = TRACEPARENT_PATTERN.exec(value.trim());
  if (!match) {
    return false;
  }

  return match[1] !== ZERO_TRACE_ID && match[2] !== ZERO_SPAN_ID;
}

export function extractTraceId(traceParent: string | null | undefined): string | null {
  if (!isValidTraceParent(traceParent)) {
    return null;
  }

  const match = TRACEPARENT_PATTERN.exec(traceParent.trim());
  return match ? match[1].toLowerCase() : null;
}
