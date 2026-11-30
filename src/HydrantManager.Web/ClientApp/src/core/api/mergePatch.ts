export type MergePatch<TTarget> = {
  [TKey in keyof TTarget]?: NonNullable<TTarget[TKey]> extends readonly unknown[]
    ? TTarget[TKey] | null
    : NonNullable<TTarget[TKey]> extends Record<string, unknown>
      ? MergePatch<NonNullable<TTarget[TKey]>> | null
      : TTarget[TKey] | null;
};

function isPlainRecord(value: unknown): value is Record<string, unknown> {
  return (
    typeof value === 'object' && value !== null && !Array.isArray(value) && !(value instanceof Date)
  );
}

function areArraysEqual(left: readonly unknown[], right: readonly unknown[]): boolean {
  if (left.length !== right.length) {
    return false;
  }
  for (let index = 0; index < left.length; index += 1) {
    if (!areValuesEqual(left[index], right[index])) {
      return false;
    }
  }
  return true;
}

function areValuesEqual(left: unknown, right: unknown): boolean {
  if (Object.is(left, right)) {
    return true;
  }
  if (left instanceof Date || right instanceof Date) {
    return (
      left instanceof Date && right instanceof Date && Object.is(left.getTime(), right.getTime())
    );
  }
  if (Array.isArray(left) && Array.isArray(right)) {
    return areArraysEqual(left, right);
  }
  if (isPlainRecord(left) && isPlainRecord(right)) {
    const leftDefinedEntries = Object.entries(left).filter(
      ([, entryValue]) => entryValue !== undefined
    );
    const rightDefinedKeys = Object.keys(right).filter((key) => right[key] !== undefined);
    if (leftDefinedEntries.length !== rightDefinedKeys.length) {
      return false;
    }
    return leftDefinedEntries.every(
      ([key, entryValue]) => Object.hasOwn(right, key) && areValuesEqual(entryValue, right[key])
    );
  }
  return false;
}

function sanitizeValue(value: unknown): unknown {
  if (Array.isArray(value)) {
    return value.map((item) => sanitizeValue(item));
  }
  if (isPlainRecord(value)) {
    return stripUndefinedFields(value);
  }
  return value;
}

/**
 * Entfernt explizit alle `undefined`-Properties, behaelt aber explizite `null`-Werte fuer RFC 7396 bei.
 */
export function stripUndefinedFields<TPatch extends object>(
  patch: TPatch
): Record<string, unknown> {
  const cleaned: Record<string, unknown> = {};

  for (const [key, value] of Object.entries(patch)) {
    if (value === undefined) {
      continue;
    }
    cleaned[key] = sanitizeValue(value);
  }

  return cleaned;
}

/**
 * Berechnet einen minimalen RFC-7396-JSON-Merge-Patch zwischen Basis- und Zielzustand.
 */
export function createMergePatch<TTarget extends object>(
  base: TTarget,
  updated: Partial<TTarget>
): MergePatch<TTarget> {
  const patch: Record<string, unknown> = {};
  const baseRecord = base as Record<string, unknown>;

  for (const [key, nextValue] of Object.entries(updated)) {
    if (nextValue === undefined) {
      continue;
    }

    const previousValue = baseRecord[key];
    if (nextValue === null) {
      if (previousValue !== null && previousValue !== undefined) {
        patch[key] = null;
      }
      continue;
    }

    if (isPlainRecord(previousValue) && isPlainRecord(nextValue)) {
      const nestedPatch = createMergePatch(previousValue, nextValue);
      if (Object.keys(nestedPatch).length > 0) {
        patch[key] = nestedPatch;
      }
      continue;
    }

    if (!areValuesEqual(previousValue, nextValue)) {
      patch[key] = sanitizeValue(nextValue);
    }
  }

  return patch as MergePatch<TTarget>;
}
