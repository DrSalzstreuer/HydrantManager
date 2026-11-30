import '@styles/main.scss';
import { registerServiceWorker } from '@core/pwa';
import { BasePageController, bootstrapPage } from '@core/ui';

/**
 * Seiten-Controller fuer die globale App-Shell (PWA Service Worker & Netzwerk-Statusanzeige).
 */
export class AppShellPageController extends BasePageController {
  protected onMount(): void {
    registerServiceWorker({ signal: this.signal, root: this.root });
  }
}

bootstrapPage(() => new AppShellPageController());
