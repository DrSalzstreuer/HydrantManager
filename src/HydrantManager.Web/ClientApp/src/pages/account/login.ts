import { qs } from '@core/dom';
import { signInWithPasskey } from '@features/auth';

const passkeyButton = qs<HTMLButtonElement>(document, '#hm-passkey-login-btn');
const statusBanner = qs<HTMLElement>(document, '#hm-passkey-status');

if (passkeyButton) {
  passkeyButton.addEventListener('click', () => {
    void handlePasskeyLogin(passkeyButton);
  });
}

async function handlePasskeyLogin(button: HTMLButtonElement): Promise<void> {
  if (statusBanner) {
    statusBanner.hidden = true;
    statusBanner.textContent = '';
  }

  button.disabled = true;
  const originalLabel = button.textContent ?? 'Mit Passkey anmelden';
  button.textContent = 'Passkey wird geprüft…';

  try {
    const redirectUrl = await signInWithPasskey(button.dataset.returnUrl);
    window.location.assign(redirectUrl || '/');
  } catch (error) {
    if (statusBanner) {
      statusBanner.textContent =
        error instanceof Error ? error.message : 'Passkey-Anmeldung fehlgeschlagen.';
      statusBanner.hidden = false;
    }
    button.disabled = false;
    button.textContent = originalLabel;
  }
}
