import { delegate, qs, qsRequired, qsa, setButtonBusy } from '@core/dom';
import { ApiError } from '@core/http';
import type { NotificationChannel, NotificationSeverity } from '@shared/notifications';

export interface BasePageControllerOptions {
  root?: ParentNode;
  notificationChannel?: NotificationChannel;
}

/**
 * Abstrakte Basisklasse fuer Seiten- und Widget-Controller mit idempotentem Lifecycle,
 * automatischer AbortSignal-Bereinigung aller DOM-Listener, Busy-Steuerung und Fehler-Feedback.
 */
export abstract class BasePageController {
  protected readonly root: ParentNode;
  private notificationChannel?: NotificationChannel;
  private abortController: AbortController | null = null;
  private isMounted = false;

  public constructor(options: BasePageControllerOptions = {}) {
    this.root = options.root ?? document;
    this.notificationChannel = options.notificationChannel;
  }

  public get mounted(): boolean {
    return this.isMounted;
  }

  protected get signal(): AbortSignal {
    if (!this.abortController) {
      throw new Error('BasePageController muss vor dem Zugriff auf signal gemountet werden.');
    }
    return this.abortController.signal;
  }

  protected setNotificationChannel(channel: NotificationChannel | undefined): void {
    this.notificationChannel = channel;
  }

  public mount(): void {
    if (this.isMounted) {
      return;
    }

    this.abortController = new AbortController();
    this.isMounted = true;
    this.onMount();
  }

  public dispose(): void {
    if (!this.isMounted) {
      return;
    }

    this.isMounted = false;
    try {
      this.onDispose();
    } finally {
      this.abortController?.abort();
    }
  }

  protected abstract onMount(): void;

  protected onDispose(): void {
    // Optionale Ressourcenbereinigung in Unterklassen
  }

  protected query<TElement extends Element>(selector: string): TElement | null {
    return qs<TElement>(this.root, selector);
  }

  protected queryRequired<TElement extends Element>(selector: string): TElement {
    return qsRequired<TElement>(this.root, selector);
  }

  protected queryAll<TElement extends Element>(selector: string): TElement[] {
    return qsa<TElement>(this.root, selector);
  }

  protected on(
    target: EventTarget | string | null,
    eventType: string,
    listener: EventListener,
    options?: AddEventListenerOptions
  ): void {
    const resolvedTarget = typeof target === 'string' ? this.query(target) : target;
    if (!resolvedTarget) {
      return;
    }

    resolvedTarget.addEventListener(eventType, listener, {
      ...options,
      signal: this.signal
    });
  }

  protected delegate<TTarget extends Element>(
    eventType: string,
    selector: string,
    handler: (event: Event, matchedTarget: TTarget) => void,
    options?: AddEventListenerOptions
  ): () => void {
    return delegate<TTarget>(this.root, eventType, selector, handler, {
      ...options,
      signal: this.signal
    });
  }

  protected notify(severity: NotificationSeverity, message: string, title?: string): void {
    this.notificationChannel?.notify({ severity, message, title });
  }

  protected clearNotifications(): void {
    this.notificationChannel?.clear();
  }

  protected handleError(error: unknown, fallbackMessage = 'Ein Fehler ist aufgetreten.'): ApiError {
    const apiError = ApiError.fromUnknown(error);
    if (!apiError.isAborted) {
      this.notify('error', apiError.message || fallbackMessage, apiError.title);
    }
    return apiError;
  }

  protected async runBusy<TResult>(
    button: HTMLButtonElement | null,
    busyLabel: string,
    task: (signal: AbortSignal) => Promise<TResult>
  ): Promise<TResult> {
    setButtonBusy(button, true, busyLabel);
    try {
      return await task(this.signal);
    } finally {
      setButtonBusy(button, false);
    }
  }
}

export function bootstrapPage<TController extends BasePageController>(
  factory: () => TController
): TController {
  const controller = factory();

  if (typeof document === 'undefined' || typeof window === 'undefined') {
    return controller;
  }

  if (document.readyState === 'loading') {
    document.addEventListener(
      'DOMContentLoaded',
      () => {
        controller.mount();
      },
      { once: true }
    );
  } else {
    controller.mount();
  }

  window.addEventListener(
    'pagehide',
    () => {
      controller.dispose();
    },
    { once: true }
  );

  return controller;
}
