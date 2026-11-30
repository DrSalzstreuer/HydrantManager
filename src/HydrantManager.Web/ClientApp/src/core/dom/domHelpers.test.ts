import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  delegate,
  escapeHtml,
  qs,
  qsRequired,
  qsa,
  readAntiForgeryToken,
  setButtonBusy,
  setElementHidden
} from './domHelpers';

describe('DOM-Hilfsfunktionen', () => {
  afterEach(() => {
    document.head.innerHTML = '';
    document.body.innerHTML = '';
  });

  it('maskiert HTML-Sonderzeichen sicher gegen XSS', () => {
    const escaped = escapeHtml('<script>alert("x&\'y")</script>');

    expect(escaped).toBe('&lt;script&gt;alert(&quot;x&amp;&#39;y&quot;)&lt;/script&gt;');
  });

  it('findet einzelne und mehrere Elemente ueber qs, qsRequired und qsa', () => {
    document.body.innerHTML = `
      <section id="root">
        <button class="hm-item">A</button>
        <button class="hm-item">B</button>
      </section>
    `;

    const first = qs<HTMLButtonElement>(document, '.hm-item');
    const required = qsRequired<HTMLElement>(document, '#root');
    const all = qsa<HTMLButtonElement>(document, '.hm-item');

    expect(first?.textContent).toBe('A');
    expect(required.id).toBe('root');
    expect(all).toHaveLength(2);
    expect(() => qsRequired(document, '#missing')).toThrowError(/#missing/);
  });

  it('delegiert Ereignisse an passende Kindelemente und entfernt Listener per AbortSignal', () => {
    document.body.innerHTML = `
      <div id="container">
        <button class="action" data-id="h-1"><span>Klick</span></button>
      </div>
    `;

    const controller = new AbortController();
    const clicks: string[] = [];
    const container = qsRequired<HTMLElement>(document, '#container');

    delegate<HTMLButtonElement>(
      container,
      'click',
      '.action',
      (_event, button) => {
        clicks.push(button.dataset.id ?? '');
      },
      { signal: controller.signal }
    );

    const span = qsRequired<HTMLElement>(document, '.action span');
    span.click();
    controller.abort();
    span.click();

    expect(clicks).toEqual(['h-1']);
  });

  it('liest das Anti-Forgery-Token aus Meta-Tag oder Hidden-Input ohne leere Werte', () => {
    expect(readAntiForgeryToken()).toBeNull();

    document.body.innerHTML =
      '<input type="hidden" name="__RequestVerificationToken" value="form-token-1" />';
    expect(readAntiForgeryToken()).toBe('form-token-1');

    document.head.innerHTML = '<meta name="request-verification-token" content="meta-token-2" />';
    expect(readAntiForgeryToken()).toBe('meta-token-2');

    document.head.innerHTML = '<meta name="request-verification-token" content="   " />';
    expect(readAntiForgeryToken()).toBe('form-token-1');
  });

  it('schaltet Sichtbarkeit und Busy-Zustand von Buttons konsistent um', () => {
    document.body.innerHTML = `
      <div id="banner">Meldung</div>
      <button id="save-btn" type="button">Speichern</button>
    `;

    const banner = qsRequired<HTMLElement>(document, '#banner');
    const button = qsRequired<HTMLButtonElement>(document, '#save-btn');

    setElementHidden(banner, true);
    expect(banner.hidden).toBe(true);

    setButtonBusy(button, true, 'Wird gespeichert…');
    expect(button.disabled).toBe(true);
    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.textContent).toBe('Wird gespeichert…');

    setButtonBusy(button, false);
    expect(button.disabled).toBe(false);
    expect(button.hasAttribute('aria-busy')).toBe(false);
    expect(button.textContent).toBe('Speichern');

    const emptyHandler = vi.fn();
    expect(emptyHandler).not.toHaveBeenCalled();
  });
});
