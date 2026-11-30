import { qs } from '@core/dom';

export interface RegisterServiceWorkerOptions {
  signal?: AbortSignal;
  root?: ParentNode;
}

export function registerServiceWorker(options: RegisterServiceWorkerOptions = {}): () => void {
  const { signal, root = document } = options;

  const handleLoad = (): void => {
    navigator.serviceWorker.register('/dist/sw.js', { scope: '/' }).catch(() => {
      // Progressive enhancement
    });
  };

  if ('serviceWorker' in navigator) {
    window.addEventListener('load', handleLoad, { signal });
  }

  const badge = qs<HTMLElement>(root, '#pwa-network-status');
  if (!badge) {
    return () => {
      window.removeEventListener('load', handleLoad);
    };
  }

  const updateNetworkBadge = (): void => {
    const online = navigator.onLine;
    badge.textContent = online ? 'Online' : 'Offline-Modus';
    badge.classList.toggle('hm-pill--online', online);
    badge.classList.toggle('hm-pill--offline', !online);
  };

  window.addEventListener('online', updateNetworkBadge, { signal });
  window.addEventListener('offline', updateNetworkBadge, { signal });
  updateNetworkBadge();

  return () => {
    window.removeEventListener('load', handleLoad);
    window.removeEventListener('online', updateNetworkBadge);
    window.removeEventListener('offline', updateNetworkBadge);
  };
}
