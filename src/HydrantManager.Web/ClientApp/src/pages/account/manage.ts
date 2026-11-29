import { qs } from '@core/dom';
import { registerPasskey, renderTotpQrCodes } from '@features/auth';

void renderTotpQrCodes();

const registerButton = qs<HTMLButtonElement>(document, '#hm-passkey-register-btn');
const nameInput = qs<HTMLInputElement>(document, '#hm-passkey-name');
const statusBanner = qs<HTMLElement>(document, '#hm-passkey-register-status');

if (registerButton) {
  registerButton.addEventListener('click', () => {
    void handlePasskeyRegistration(registerButton);
  });
}

async function handlePasskeyRegistration(button: HTMLButtonElement): Promise<void> {
  if (statusBanner) {
    statusBanner.hidden = true;
    statusBanner.textContent = '';
  }

  button.disabled = true;
  const originalLabel = button.textContent ?? 'Neuen Passkey registrieren';
  button.textContent = 'Passkey wird erstellt…';

  try {
    await registerPasskey(nameInput?.value ?? '');
    window.location.reload();
  } catch (error) {
    if (statusBanner) {
      statusBanner.textContent =
        error instanceof Error ? error.message : 'Passkey konnte nicht erstellt werden.';
      statusBanner.hidden = false;
    }
    button.disabled = false;
    button.textContent = originalLabel;
  }
}
