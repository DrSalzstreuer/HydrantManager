const UUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

let lastTimestampMs = 0;
let lastSequence = 0;

function fillRandomBytes(buffer: Uint8Array<ArrayBuffer>): void {
  if (
    typeof globalThis.crypto !== 'undefined' &&
    typeof globalThis.crypto.getRandomValues === 'function'
  ) {
    globalThis.crypto.getRandomValues(buffer);
    return;
  }

  for (let index = 0; index < buffer.length; index += 1) {
    buffer[index] = Math.floor(Math.random() * 256);
  }
}

function toHex(byteValue: number): string {
  return byteValue.toString(16).padStart(2, '0');
}

/**
 * Erzeugt eine zeitlich sortierbare UUIDv7 gemaess RFC 9562 (monoton innerhalb derselben Millisekunde).
 */
export function generateUuidV7(): string {
  let timestampMs = Date.now();
  const randomBytes = new Uint8Array(10);
  fillRandomBytes(randomBytes);

  if (timestampMs <= lastTimestampMs) {
    lastSequence = (lastSequence + 1) & 0x0fff;
    if (lastSequence === 0) {
      timestampMs = lastTimestampMs + 1;
    } else {
      timestampMs = lastTimestampMs;
    }
  } else {
    lastSequence = ((randomBytes[0] & 0x0f) << 8) | randomBytes[1];
  }
  lastTimestampMs = timestampMs;

  const bytes = new Uint8Array(16);
  const timestampBigInt = BigInt(timestampMs);
  bytes[0] = Number((timestampBigInt >> 40n) & 0xffn);
  bytes[1] = Number((timestampBigInt >> 32n) & 0xffn);
  bytes[2] = Number((timestampBigInt >> 24n) & 0xffn);
  bytes[3] = Number((timestampBigInt >> 16n) & 0xffn);
  bytes[4] = Number((timestampBigInt >> 8n) & 0xffn);
  bytes[5] = Number(timestampBigInt & 0xffn);

  // Version 7 (0111) + 12-Bit-Monotoniezaehler
  bytes[6] = 0x70 | ((lastSequence >> 8) & 0x0f);
  bytes[7] = lastSequence & 0xff;

  // Variante RFC 4122/9562 (10xx) + 62 Zufallsbits
  bytes[8] = 0x80 | (randomBytes[2] & 0x3f);
  for (let index = 9; index < 16; index += 1) {
    bytes[index] = randomBytes[index - 6];
  }

  const hexParts: string[] = [];
  for (let index = 0; index < bytes.length; index += 1) {
    hexParts.push(toHex(bytes[index]));
  }

  const hex = hexParts.join('');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20, 32)}`;
}

export function isValidUuid(value: string | null | undefined): value is string {
  return typeof value === 'string' && UUID_PATTERN.test(value.trim());
}
