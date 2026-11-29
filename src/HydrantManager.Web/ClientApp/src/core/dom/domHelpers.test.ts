import { describe, expect, it } from 'vitest';
import { escapeHtml, qs, qsa } from './domHelpers';

describe('DOM-Hilfsfunktionen', () => {
  it('maskiert HTML-Sonderzeichen sicher gegen XSS', () => {
    const escaped = escapeHtml('<script>alert("x&\'y")</script>');

    expect(escaped).toBe('&lt;script&gt;alert(&quot;x&amp;&#39;y&quot;)&lt;/script&gt;');
  });

  it('findet einzelne und mehrere Elemente ueber qs und qsa', () => {
    document.body.innerHTML = `
      <section id="root">
        <button class="hm-item">A</button>
        <button class="hm-item">B</button>
      </section>
    `;

    const first = qs<HTMLButtonElement>(document, '.hm-item');
    const all = qsa<HTMLButtonElement>(document, '.hm-item');

    expect(first?.textContent).toBe('A');
    expect(all).toHaveLength(2);
  });
});
