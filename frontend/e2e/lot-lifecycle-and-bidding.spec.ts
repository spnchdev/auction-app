import { expect, test } from '@playwright/test';
import { loginViaUi, logoutViaUi } from './helpers/auth';

test.describe('Lot Creation, Edit, Bidding, and Cancellation', () => {
  test('seller creates and edits a lot, buyer places a bid, and seller cancels an unbid lot', async ({
    page
  }) => {
    const stamp = Date.now();
    const initialTitle = `E2E Brass Compass ${stamp}`;
    const updatedTitle = `E2E Brass Compass Updated ${stamp}`;
    const cancelTitle = `E2E Draft Sextant ${stamp}`;

    // 1. Seller creates first lot
    await loginViaUi(page, 'seller@auction.local', 'SellerPass1');
    await page.goto('/lots/create');

    await page.locator('input[formControlName="title"]').fill(initialTitle);
    await page
      .locator('textarea[formControlName="description"]')
      .fill('Precision maritime compass for E2E lifecycle verification.');
    await page.locator('input[formControlName="startPrice"]').fill('40');
    await page.locator('input[formControlName="bidStep"]').fill('5');
    await page.locator('button[type="submit"]').click();

    await expect(page).toHaveURL(/\/lots\/(?!create)[a-f0-9-]+$/i);
    await expect(page.locator('h1')).toContainText(initialTitle);
    const createdLotUrl = page.url();

    // 2. Seller edits lot from Profile -> My Lots
    await page.goto('/profile');
    await page.locator('aside button', { hasText: /My Lots|Мої лоти/i }).click();
    const row = page.locator('tbody tr', { hasText: initialTitle });
    await expect(row).toBeVisible();
    await row.locator('a', { hasText: /Edit|Редагувати/i }).click();

    await expect(page).toHaveURL(/\/lots\/.+\/edit$/);
    const titleInput = page.locator('input[formControlName="title"]');
    await expect(titleInput).toHaveValue(initialTitle);
    await titleInput.fill(updatedTitle);
    await page.locator('button[type="submit"]').click();

    await expect(page).toHaveURL(createdLotUrl);
    await expect(page.locator('h1')).toContainText(updatedTitle);

    // 3. Seller creates a second 0-bid lot and cancels it
    await page.goto('/lots/create');
    await page.locator('input[formControlName="title"]').fill(cancelTitle);
    await page
      .locator('textarea[formControlName="description"]')
      .fill('Temporary lot created solely to verify seller cancellation.');
    await page.locator('input[formControlName="startPrice"]').fill('30');
    await page.locator('input[formControlName="bidStep"]').fill('5');
    await page.locator('button[type="submit"]').click();
    await expect(page).toHaveURL(/\/lots\/(?!create)[a-f0-9-]+$/i);

    await page.goto('/profile');
    await page.locator('aside button', { hasText: /My Lots|Мої лоти/i }).click();
    const cancelRow = page.locator('tbody tr', { hasText: cancelTitle });
    await expect(cancelRow).toBeVisible();
    await cancelRow.locator('button', { hasText: /Cancel|Скасувати/i }).click();
    await expect(cancelRow).toContainText(/Cancelled|Скасований/i);

    await logoutViaUi(page);

    // 4. Buyer places a bid on the updated lot
    await loginViaUi(page, 'bob@auction.local', 'BuyerPass1');
    await page.goto(createdLotUrl);

    const bidInput = page.locator('input[type="number"]').first();
    await bidInput.fill('45');
    await page.locator('button', { hasText: /Place Bid|Зробити ставку/i }).first().click();

    await expect(page.locator('main')).toContainText('$45.00');
    await logoutViaUi(page);
  });
});
