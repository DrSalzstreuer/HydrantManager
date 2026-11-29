export function registerServiceWorker(): void {
  if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => {
      navigator.serviceWorker.register('/dist/sw.js', { scope: '/' }).catch(() => {
        // Progressive enhancement
      });
    });
  }

  const badge = document.getElementById('pwa-network-status');
  if (!badge) {
    return;
  }

  const updateNetworkBadge = (): void => {
    const online = navigator.onLine;
    badge.textContent = online ? 'Online' : 'Offline-Modus';
    badge.classList.toggle('hm-pill--online', online);
    badge.classList.toggle('hm-pill--offline', !online);
  };

  window.addEventListener('online', updateNetworkBadge);
  window.addEventListener('offline', updateNetworkBadge);
  updateNetworkBadge();
}
