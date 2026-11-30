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
  if (Array.isArray(left) && Array.isArray(right)) {
    return areArraysEqual(left, right);
  }
  if (isPlainRecord(left) && isPlainRecord(right)) {
    const leftKeys = Object.keys(left);
    const rightKeys = Object.keys(right);
    if (leftKeys.length !== rightKeys.length) {
      return false;
    }
    return leftKeys.every((key) => areValuesEqual(left[key], right[key]));
  }
  return false;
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
    if (isPlainRecord(value)) {
      cleaned[key] = stripUndefinedFields(value);
    } else {
      cleaned[key] = value;
    }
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
      patch[key] = isPlainRecord(nextValue) ? stripUndefinedFields(nextValue) : nextValue;
    }
  }

  return patch as MergePatch<TTarget>;
}
