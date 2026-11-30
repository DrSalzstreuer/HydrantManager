const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function isNonEmptyString(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0;
}

export function isValidEmail(value: string | null | undefined): boolean {
  if (!isNonEmptyString(value)) {
    return false;
  }
  return EMAIL_PATTERN.test(value.trim());
}

export function isValidCoordinates(latitude: number, longitude: number): boolean {
  return (
    Number.isFinite(latitude) &&
    Number.isFinite(longitude) &&
    latitude >= -90 &&
    latitude <= 90 &&
    longitude >= -180 &&
    longitude <= 180
  );
}

export function collectValidationErrors(
  fieldRules: Record<string, ReadonlyArray<string | null | undefined>>
): Record<string, string[]> {
  const collected: Record<string, string[]> = {};

  for (const [fieldName, messages] of Object.entries(fieldRules)) {
    const validMessages = messages.filter((message): message is string =>
      isNonEmptyString(message)
    );
    if (validMessages.length > 0) {
      collected[fieldName] = validMessages.map((message) => message.trim());
    }
  }

  return collected;
}
