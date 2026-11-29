import { expect, test } from '@playwright/test';

test.describe('Anmelde-Seite (Desktop & Mobil)', () => {
  test('zeigt Passwort-Login und Passkey-Schaltflaeche an', async ({ page }) => {
    await page.goto('/Account/Login');

    await expect(page.getByRole('heading', { name: 'Anmeldung am HydrantManager' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Mit Passkey anmelden' })).toBeVisible();
  });
});
