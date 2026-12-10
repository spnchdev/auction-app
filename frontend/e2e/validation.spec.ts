import { expect, test } from '@playwright/test';
import { loginViaUi, logoutViaUi } from './helpers/auth';

test.describe('Client-Side Form and Input Validation', () => {
  test('shows inline password complexity and mismatch errors on /register without navigating away', async ({
    page
  }) => {
    await page.goto('/register');

    await page.locator('input[formControlName="fullName"]').fill('Validation Test User');
    await page.locator('input[formControlName="email"]').fill('validation-test@auction.local');
    await page.locator('input[formControlName="password"]').fill('weakpass');

    const confirmPasswordInput = page.locator('input[formControlName="confirmPassword"]');
    await confirmPasswordInput.fill('differentpass');
    await confirmPasswordInput.blur();

    await expect(
      page.locator('[role="alert"]', {
        hasText:
          /Password must include uppercase, lowercase, and a digit\.|Пароль має містити велику літеру, малу літеру та цифру\./i
      })
    ).toBeVisible();

    await expect(
      page.locator('[role="alert"]', {
        hasText: /Passwords do not match\.|Паролі не збігаються\./i
      })
    ).toBeVisible();

    await expect(page.locator('button[type="submit"]')).toBeDisabled();
    await expect(page).toHaveURL(/\/register$/);
  });

  test('shows inline error on /catalog when minPrice exceeds maxPrice', async ({ page }) => {
    await page.goto('/catalog');

    const minPriceInput = page.locator('aside input[type="number"]').nth(0);
    const maxPriceInput = page.locator('aside input[type="number"]').nth(1);

    await expect(minPriceInput).toBeVisible();
    await minPriceInput.fill('500');
    await maxPriceInput.fill('100');

    await expect(
      page.locator('aside [role="alert"]', {
        hasText:
          /Minimum price cannot exceed maximum price\.|Мінімальна ціна не може перевищувати максимальну\./i
      })
    ).toBeVisible();
  });

  test('shows inline error on active lot detail when bid is below minimum next bid', async ({
    page
  }) => {
    await loginViaUi(page, 'alice@auction.local', 'BuyerPass1');

    await page.goto('/catalog');

    // Exclude scheduled lots so the selected card is guaranteed to be Active
    const scheduledCheckbox = page
      .locator('aside label', { hasText: /Upcoming|Заплановані/i })
      .locator('input[type="checkbox"]');
    if (await scheduledCheckbox.isChecked()) {
      await scheduledCheckbox.uncheck();
    }

    const firstLotLink = page.locator('app-lot-card a.font-display').first();
    await expect(firstLotLink).toBeVisible();
    await firstLotLink.click();

    await expect(page).toHaveURL(/\/lots\/.+/);

    const bidInput = page.locator('input[type="number"]').first();
    await expect(bidInput).toBeVisible();
    await bidInput.fill('1');

    await page.locator('button', { hasText: /Place Bid|Зробити ставку/i }).first().click();

    await expect(
      page.locator('[role="alert"]', {
        hasText:
          /Bid must be at least the minimum next bid\.|Ставка має бути не меншою за мінімальну наступну ставку\./i
      })
    ).toBeVisible();

    await logoutViaUi(page);
  });
});
