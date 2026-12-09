import { expect, Page } from '@playwright/test';

export async function loginViaUi(page: Page, email: string, password: string): Promise<void> {
  await page.goto('/login');
  await page.locator('input[formControlName="email"]').fill(email);
  await page.locator('input[formControlName="password"]').fill(password);
  await page.locator('button[type="submit"]').click();
  await expect(page).not.toHaveURL(/\/login$/);
  await expect(page.locator('header button', { hasText: /Sign Out|Вийти/i }).first()).toBeVisible();
}

export async function logoutViaUi(page: Page): Promise<void> {
  const logoutBtn = page.locator('header button', { hasText: /Sign Out|Вийти/i }).first();
  if (await logoutBtn.isVisible()) {
    await logoutBtn.click();
  }
  await page.evaluate(() => localStorage.removeItem('auction_platform_jwt'));
}
