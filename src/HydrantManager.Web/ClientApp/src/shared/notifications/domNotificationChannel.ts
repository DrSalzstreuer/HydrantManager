import { setElementHidden } from '@core/dom';
import type {
  NotificationChannel,
  NotificationSeverity,
  UiNotification
} from './notificationTypes';

const SEVERITY_CLASS_MAP: Record<NotificationSeverity, string> = {
  info: 'hm-alert--info',
  success: 'hm-alert--ok',
  warning: 'hm-alert--warn',
  error: 'hm-alert--error'
};

const ALL_SEVERITY_CLASSES = Object.values(SEVERITY_CLASS_MAP);

export interface DomNotificationChannelOptions {
  dispatchCustomEvent?: boolean;
  eventTarget?: EventTarget | null;
}

/**
 * Rendert UI-Benachrichtigungen XSS-sicher via textContent in ein .hm-alert-Element
 * und sendet optional das CustomEvent "hm:notification".
 */
export class DomNotificationChannel implements NotificationChannel {
  private readonly element: HTMLElement | null;
  private readonly dispatchCustomEvent: boolean;
  private readonly eventTarget: EventTarget | null;

  public constructor(element: HTMLElement | null, options: DomNotificationChannelOptions = {}) {
    this.element = element;
    this.dispatchCustomEvent = options.dispatchCustomEvent ?? true;
    this.eventTarget =
      options.eventTarget !== undefined
        ? options.eventTarget
        : (element ?? (typeof document !== 'undefined' ? document : null));
  }

  public notify(notification: UiNotification): void {
    if (this.element) {
      this.element.classList.add('hm-alert');
      this.element.classList.remove(...ALL_SEVERITY_CLASSES);
      this.element.classList.add(SEVERITY_CLASS_MAP[notification.severity]);
      this.element.setAttribute(
        'role',
        notification.severity === 'error' || notification.severity === 'warning'
          ? 'alert'
          : 'status'
      );
      this.element.textContent = notification.title
        ? `${notification.title}: ${notification.message}`
        : notification.message;
      setElementHidden(this.element, false);
    }

    if (this.dispatchCustomEvent && this.eventTarget && typeof CustomEvent !== 'undefined') {
      this.eventTarget.dispatchEvent(
        new CustomEvent<UiNotification>('hm:notification', {
          detail: notification,
          bubbles: true
        })
      );
    }
  }

  public clear(): void {
    if (!this.element) {
      return;
    }

    this.element.textContent = '';
    setElementHidden(this.element, true);
  }
}
