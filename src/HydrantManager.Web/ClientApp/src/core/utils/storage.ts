function resolveBrowserStorage(kind: 'local' | 'session'): Storage | null {
  try {
    if (typeof window === 'undefined') {
      return null;
    }
    return kind === 'local' ? window.localStorage : window.sessionStorage;
  } catch {
    return null;
  }
}

/**
 * Typsicherer Wrapper um Web Storage mit Schutz vor SSR-, Quota- und JSON-Fehlern.
 */
export class TypedStorage<TValue> {
  private readonly storageKey: string;
  private readonly backingStorage: Storage | null;

  public constructor(storageKey: string, backingStorage?: Storage | null) {
    this.storageKey = storageKey;
    this.backingStorage =
      backingStorage === undefined ? resolveBrowserStorage('local') : backingStorage;
  }

  public static local<TValue>(storageKey: string): TypedStorage<TValue> {
    return new TypedStorage<TValue>(storageKey, resolveBrowserStorage('local'));
  }

  public static session<TValue>(storageKey: string): TypedStorage<TValue> {
    return new TypedStorage<TValue>(storageKey, resolveBrowserStorage('session'));
  }

  public get(): TValue | null {
    if (!this.backingStorage) {
      return null;
    }

    try {
      const raw = this.backingStorage.getItem(this.storageKey);
      if (raw === null) {
        return null;
      }
      return JSON.parse(raw) as TValue;
    } catch {
      return null;
    }
  }

  public getOrDefault(fallback: TValue): TValue {
    const stored = this.get();
    return stored === null ? fallback : stored;
  }

  public set(value: TValue): boolean {
    if (!this.backingStorage) {
      return false;
    }

    try {
      this.backingStorage.setItem(this.storageKey, JSON.stringify(value));
      return true;
    } catch {
      return false;
    }
  }

  public remove(): boolean {
    if (!this.backingStorage) {
      return false;
    }

    try {
      this.backingStorage.removeItem(this.storageKey);
      return true;
    } catch {
      return false;
    }
  }
}
