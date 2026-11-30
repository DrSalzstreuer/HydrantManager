export function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

export function qs<TElement extends Element>(root: ParentNode, selector: string): TElement | null {
  return root.querySelector<TElement>(selector);
}

export function qsRequired<TElement extends Element>(root: ParentNode, selector: string): TElement {
  const element = root.querySelector<TElement>(selector);
  if (!element) {
    throw new Error(`Erforderliches DOM-Element nicht gefunden: ${selector}`);
  }
  return element;
}

export function qsa<TElement extends Element>(root: ParentNode, selector: string): TElement[] {
  return Array.from(root.querySelectorAll<TElement>(selector));
}

export function delegate<TTarget extends Element>(
  root: ParentNode,
  eventType: string,
  selector: string,
  handler: (event: Event, matchedTarget: TTarget) => void,
  options?: AddEventListenerOptions
): () => void {
  const listener: EventListener = (event) => {
    const rawTarget = event.target;
    if (!(rawTarget instanceof Element)) {
      return;
    }

    const matched = rawTarget.closest<TTarget>(selector);
    if (!matched) {
      return;
    }

    if (root instanceof Node && !root.contains(matched)) {
      return;
    }

    handler(event, matched);
  };

  root.addEventListener(eventType, listener, options);
  return () => {
    root.removeEventListener(eventType, listener, options);
  };
}

export function readAntiForgeryToken(root: ParentNode = document): string | null {
  const meta = root.querySelector<HTMLMetaElement>('meta[name="request-verification-token"]');
  const metaToken = meta?.content?.trim();
  if (metaToken) {
    return metaToken;
  }

  const hiddenInput = root.querySelector<HTMLInputElement>(
    'input[name="__RequestVerificationToken"]'
  );
  const inputToken = hiddenInput?.value?.trim();
  if (inputToken) {
    return inputToken;
  }

  return null;
}

export function setElementHidden(element: HTMLElement | null, hidden: boolean): void {
  if (!element) {
    return;
  }
  element.hidden = hidden;
}

export function setButtonBusy(
  button: HTMLButtonElement | null,
  busy: boolean,
  busyLabel?: string,
  fallbackIdleLabel?: string
): string {
  if (!button) {
    return fallbackIdleLabel ?? '';
  }

  if (busy) {
    const currentLabel =
      button.dataset.hmIdleLabel ?? button.textContent ?? fallbackIdleLabel ?? '';
    button.dataset.hmIdleLabel = currentLabel;
    button.disabled = true;
    button.setAttribute('aria-busy', 'true');
    if (busyLabel !== undefined) {
      button.textContent = busyLabel;
    }
    return currentLabel;
  }

  const idleLabel = button.dataset.hmIdleLabel ?? fallbackIdleLabel ?? button.textContent ?? '';
  delete button.dataset.hmIdleLabel;
  button.disabled = false;
  button.removeAttribute('aria-busy');
  button.textContent = idleLabel;
  return idleLabel;
}
