import { afterEach, describe, expect, it, vi } from 'vitest';
import { DomNotificationChannel } from '@shared/notifications';
import { ApiError } from '@core/http';
import { BasePageController, bootstrapPage } from './basePageController';

class TestPageController extends BasePageController {
  public mountCalls = 0;
  public disposeCalls = 0;
  public clickedItems: string[] = [];
  public lastSignalDuringWork: AbortSignal | null = null;

  protected onMount(): void {
    this.mountCalls += 1;
    this.delegate<HTMLButtonElement>('click', '.hm-action', (_event, button) => {
      this.clickedItems.push(button.dataset.id ?? '');
    });
  }

  protected override onDispose(): void {
    this.disposeCalls += 1;
  }

  public exposeSignal(): AbortSignal {
    return this.signal;
  }

  public executeBusy(button: HTMLButtonElement | null, shouldFail = false): Promise<void> {
    return this.runBusy(button, 'Arbeitet…', async (signal) => {
      this.lastSignalDuringWork = signal;
      if (shouldFail) {
        throw new ApiError({
          status: 400,
          code: 'Validation.Error',
          message: 'Ungueltige Eingabe.',
          kind: 'validation',
          errorType: 'Validation',
          isRetryable: false,
          isTimeout: false,
          isAborted: false,
          isNetworkError: false
        });
      }
    });
  }

  public reportError(error: unknown): ApiError {
    return this.handleError(error, 'Fallback');
  }
}

describe('BasePageController Lebenszyklus und DOM-Anbindung', () => {
  afterEach(() => {
    document.body.innerHTML = '';
  });

  it('fuehrt mount und dispose idempotent aus und bricht AbortSignal samt Listenern ab', () => {
    document.body.innerHTML = `
      <div id="page">
        <button class="hm-action" data-id="eins">Eins</button>
      </div>
    `;

    const controller = new TestPageController();
    expect(controller.mounted).toBe(false);

    controller.mount();
    controller.mount();
    expect(controller.mounted).toBe(true);
    expect(controller.mountCalls).toBe(1);

    const signal = controller.exposeSignal();
    expect(signal.aborted).toBe(false);

    const button = document.querySelector<HTMLButtonElement>('.hm-action')!;
    button.click();
    expect(controller.clickedItems).toEqual(['eins']);

    controller.dispose();
    controller.dispose();
    expect(controller.mounted).toBe(false);
    expect(controller.disposeCalls).toBe(1);
    expect(signal.aborted).toBe(true);

    button.click();
    expect(controller.clickedItems).toEqual(['eins']);
  });

  it('verwaltet Busy-Zustand und leitet Fehler sauber an den NotificationChannel weiter', async () => {
    document.body.innerHTML = `
      <button id="submit-btn" type="button">Absenden</button>
      <div id="status" class="hm-alert" hidden></div>
    `;

    const button = document.getElementById('submit-btn') as HTMLButtonElement;
    const status = document.getElementById('status') as HTMLElement;
    const controller = new TestPageController({
      notificationChannel: new DomNotificationChannel(status)
    });
    controller.mount();

    await controller.executeBusy(button, false);
    expect(button.disabled).toBe(false);
    expect(button.textContent).toBe('Absenden');
    expect(controller.lastSignalDuringWork?.aborted).toBe(false);

    try {
      await controller.executeBusy(button, true);
    } catch (error) {
      controller.reportError(error);
    }

    expect(button.disabled).toBe(false);
    expect(button.textContent).toBe('Absenden');
    expect(status.hidden).toBe(false);
    expect(status.classList.contains('hm-alert--error')).toBe(true);
    expect(status.textContent).toBe('Ungueltige Eingabe.');

    controller.dispose();
  });

  it('unterdrueckt Benachrichtigungen bei abgebrochenen Requests in handleError', () => {
    document.body.innerHTML = '<div id="status" class="hm-alert" hidden></div>';
    const status = document.getElementById('status') as HTMLElement;
    const notifySpy = vi.fn();
    const controller = new TestPageController({
      notificationChannel: { notify: notifySpy, clear: vi.fn() }
    });
    controller.mount();

    const apiError = controller.reportError(new DOMException('Aborted', 'AbortError'));
    expect(apiError.isAborted).toBe(true);
    expect(notifySpy).not.toHaveBeenCalled();
    expect(status.hidden).toBe(true);
    controller.dispose();
  });

  it('mounted Controller ueber bootstrapPage automatisch und raeumt bei pagehide auf', () => {
    const controller = bootstrapPage(() => new TestPageController());

    expect(controller.mounted).toBe(true);
    window.dispatchEvent(new Event('pagehide'));
    expect(controller.mounted).toBe(false);
  });
});
