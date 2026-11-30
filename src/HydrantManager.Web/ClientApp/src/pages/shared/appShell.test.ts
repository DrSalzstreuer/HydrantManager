import { afterEach, describe, expect, it, vi } from 'vitest';
import { AppShellPageController } from './appShell';

describe('AppShellPageController', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  it('aktualisiert #pwa-network-status auf Online/Offline und entfernt Listener bei dispose()', () => {
    document.body.innerHTML =
      '<span id="pwa-network-status" class="hm-pill hm-pill--online">Online</span>';

    const onLineSpy = vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false);
    const controller = new AppShellPageController();
    controller.mount();

    const badge = document.getElementById('pwa-network-status') as HTMLElement;
    expect(badge.textContent).toBe('Offline-Modus');
    expect(badge.classList.contains('hm-pill--offline')).toBe(true);

    onLineSpy.mockReturnValue(true);
    window.dispatchEvent(new Event('online'));
    expect(badge.textContent).toBe('Online');
    expect(badge.classList.contains('hm-pill--online')).toBe(true);

    controller.dispose();

    onLineSpy.mockReturnValue(false);
    window.dispatchEvent(new Event('offline'));
    expect(badge.textContent).toBe('Online');
  });
});
