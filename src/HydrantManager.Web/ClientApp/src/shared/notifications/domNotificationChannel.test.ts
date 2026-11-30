import { afterEach, describe, expect, it, vi } from 'vitest';
import { DomNotificationChannel } from './domNotificationChannel';
import type { UiNotification } from './notificationTypes';

describe('DomNotificationChannel', () => {
  afterEach(() => {
    document.body.innerHTML = '';
  });

  it('rendert Benachrichtigungen sicher ueber textContent und setzt passende Alert-Klassen', () => {
    document.body.innerHTML = '<div id="status" class="hm-alert hm-alert--error" hidden></div>';
    const element = document.getElementById('status');
    const channel = new DomNotificationChannel(element);

    channel.notify({
      severity: 'success',
      title: 'Gespeichert',
      message: '<script>alert("xss")</script>'
    });

    expect(element?.hidden).toBe(false);
    expect(element?.classList.contains('hm-alert--ok')).toBe(true);
    expect(element?.classList.contains('hm-alert--error')).toBe(false);
    expect(element?.textContent).toBe('Gespeichert: <script>alert("xss")</script>');
    expect(element?.querySelector('script')).toBeNull();
  });

  it('leert und versteckt das Banner bei clear() wieder vollstaendig', () => {
    document.body.innerHTML = '<div id="status" class="hm-alert"></div>';
    const element = document.getElementById('status');
    const channel = new DomNotificationChannel(element);

    channel.notify({ severity: 'warning', message: 'Hinweis aktiv' });
    expect(element?.hidden).toBe(false);
    expect(element?.classList.contains('hm-alert--warn')).toBe(true);

    channel.clear();
    expect(element?.hidden).toBe(true);
    expect(element?.textContent).toBe('');
  });

  it('loest ein typisiertes CustomEvent hm:notification aus', () => {
    document.body.innerHTML = '<div id="status" class="hm-alert" hidden></div>';
    const element = document.getElementById('status');
    const received: UiNotification[] = [];
    const listener = vi.fn((event: Event) => {
      received.push((event as CustomEvent<UiNotification>).detail);
    });
    document.addEventListener('hm:notification', listener);

    const channel = new DomNotificationChannel(element);
    channel.notify({
      severity: 'info',
      message: 'Synchronisation gestartet',
      traceId: '0123456789abcdef0123456789abcdef'
    });

    document.removeEventListener('hm:notification', listener);

    expect(element?.classList.contains('hm-alert--info')).toBe(true);
    expect(received).toHaveLength(1);
    expect(received[0].severity).toBe('info');
    expect(received[0].message).toBe('Synchronisation gestartet');
  });
});
