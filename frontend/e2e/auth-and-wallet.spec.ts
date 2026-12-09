import { expect, test } from '@playwright/test';
import { loginViaUi, logoutViaUi } from './helpers/auth';

test.describe('Authentication Guard, Login, Wallet Top-Up, and Registration', () => {
  test('redirects unauthenticated /profile access to /login with returnUrl', async ({ page }) => {
    await page.goto('/profile');
    await expect(page).toHaveURL(/\/login\?returnUrl=%2Fprofile/);
  });

  test('logs in as Alice, displays wallet balance, and tops up wallet', async ({ page }) => {
    await loginViaUi(page, 'alice@auction.local', 'BuyerPass1');
    await page.goto('/profile');

    await expect(page.locator('h1')).toContainText(/Collector Dashboard|Кабінет колекціонера/i);
    await expect(page.locator('header')).toContainText('Alice Mercer');
    const balanceLocator = page.locator('main .font-mono.text-2xl.text-emerald-800').first();
    await expect(balanceLocator).toBeVisible();

    const beforeText = (await balanceLocator.innerText()).replace(/[^0-9.]/g, '');
    const beforeAmount = Number.parseFloat(beforeText);

    const depositInput = page.locator('main input[type="number"]').first();
    await depositInput.fill('25');
    await page.locator('main button', { hasText: /Deposit|Поповнити/i }).first().click();

    await expect
      .poll(async () => {
        const afterText = (await balanceLocator.innerText()).replace(/[^0-9.]/g, '');
        return Number.parseFloat(afterText);
      })
      .toBeGreaterThanOrEqual(beforeAmount + 25);

    await logoutViaUi(page);
  });

  test('registers a brand new account and logs in automatically', async ({ page }) => {
    const uniqueEmail = `e2e-${Date.now()}@auction.local`;

    await page.goto('/register');
    await page.locator('input[formControlName="fullName"]').fill('E2E Test Collector');
    await page.locator('input[formControlName="email"]').fill(uniqueEmail);
    await page.locator('input[formControlName="phone"]').fill('+380501234567');
    await page.locator('input[formControlName="password"]').fill('CollectorPass1');
    await page.locator('input[formControlName="confirmPassword"]').fill('CollectorPass1');
    await page.locator('button[type="submit"]').click();

    await expect(page).toHaveURL(/\/profile$/);
    await expect(page.locator('header')).toContainText('E2E Test Collector');

    await logoutViaUi(page);
  });
});
