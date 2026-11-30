export type NotificationSeverity = 'info' | 'success' | 'warning' | 'error';

export interface UiNotification {
  severity: NotificationSeverity;
  message: string;
  title?: string;
  code?: string;
  traceId?: string;
}

export interface NotificationChannel {
  notify(notification: UiNotification): void;
  clear(): void;
}
