import { expect, test } from '@playwright/test';
import { loginViaUi, logoutViaUi } from './helpers/auth';

test.describe('Buy Now, Escrow Payment, and Invoice Status Badge', () => {
  test('completes Buy Now -> Escrow Payment and keeps "Paid in Escrow" on a single line', async ({
    page
  }) => {
    const lotTitle = `E2E Escrow Chronograph ${Date.now()}`;

    // 1. Seller creates a low-priced Buy-Now lot
    await loginViaUi(page, 'seller@auction.local', 'SellerPass1');
    await page.goto('/lots/create');

    await page.locator('input[formControlName="title"]').fill(lotTitle);
    await page
      .locator('textarea[formControlName="description"]')
      .fill('Escrow checkout E2E verification lot with Buy Now enabled.');
    await page.locator('input[formControlName="startPrice"]').fill('10');
    await page.locator('input[formControlName="bidStep"]').fill('5');
    await page.locator('input[formControlName="buyNowPrice"]').fill('25');
    await page.locator('button[type="submit"]').click();

    await expect(page).toHaveURL(/\/lots\/(?!create)[a-f0-9-]+$/i);
    const lotUrl = page.url();
    await logoutViaUi(page);

    // 2. Buyer purchases via Buy Now
    await loginViaUi(page, 'alice@auction.local', 'BuyerPass1');
    await page.goto(lotUrl);

    await page.locator('button', { hasText: /Buy Now|Купити зараз/i }).click();
    await expect(page).toHaveURL(/\/invoices\/.+\/pay$/);

    // 3. Buyer pays invoice into escrow
    await page.locator('input[formControlName="cardholderName"]').fill('Alice Mercer');
    await page.locator('input[formControlName="email"]').fill('alice@auction.local');
    await page.locator('input[formControlName="cardNumber"]').fill('4242 4242 4242 4242');
    await page.locator('input[formControlName="expiry"]').fill('12/28');
    await page.locator('input[formControlName="cvv"]').fill('123');
    await page.locator('button[type="submit"]').click();

    await expect(page).toHaveURL(/\/profile\/invoices$/);

    // 4. Assert "Paid in Escrow" badge is rendered on a single line (no 2-line wrap)
    const row = page.locator('tbody tr', { hasText: lotTitle });
    await expect(row).toBeVisible();

    const badge = row.locator('span', { hasText: 'Paid in Escrow' });
    await expect(badge).toBeVisible();

    const whiteSpace = await badge.evaluate((el) => getComputedStyle(el).whiteSpace);
    expect(whiteSpace).toBe('nowrap');

    const box = await badge.boundingBox();
    expect(box).not.toBeNull();
    expect(box!.height).toBeLessThanOrEqual(32);

    await logoutViaUi(page);
  });
});
