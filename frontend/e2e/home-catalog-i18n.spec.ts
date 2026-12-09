import { expect, test } from '@playwright/test';

test.describe('Home, Catalog, Seeded Photos, and i18n', () => {
  test('renders editorial home page, loads seeded studio photos, and toggles EN/UK without translating AuctionHouse', async ({
    page
  }) => {
    await page.goto('/');

    const brand = page.locator('header a', { hasText: 'AuctionHouse' }).first();
    await expect(brand).toBeVisible();

    // Wait for at least one seeded lot card image to load with naturalWidth > 0
    const firstLotImg = page.locator('app-lot-card img').first();
    await expect(firstLotImg).toBeVisible();
    const naturalWidth = await firstLotImg.evaluate((img: HTMLImageElement) => img.naturalWidth);
    expect(naturalWidth).toBeGreaterThan(0);

    // Toggle EN -> UK
    await page.getByLabel('Toggle language').click();
    await expect(page.locator('header nav')).toContainText('Каталог');
    await expect(brand).toHaveText('AuctionHouse');

    // Toggle back UK -> EN
    await page.getByLabel('Toggle language').click();
    await expect(page.locator('header nav')).toContainText('Catalog');
    await expect(brand).toHaveText('AuctionHouse');
  });

  test('filters catalog lots and navigates to lot details', async ({ page }) => {
    await page.goto('/catalog');

    const firstTitleEl = page.locator('app-lot-card a.font-display').first();
    await expect(firstTitleEl).toBeVisible();
    const fullTitle = (await firstTitleEl.innerText()).trim();
    const keyword = fullTitle.split(/\s+/).find((w) => w.length >= 4) ?? fullTitle;

    const searchInput = page.locator('input[placeholder*="Search"], input[placeholder*="Пошук"]').first();
    await searchInput.fill(keyword);
    await expect(page.locator('app-lot-card', { hasText: keyword }).first()).toBeVisible();

    await page.locator('app-lot-card a.font-display', { hasText: keyword }).first().click();
    await expect(page).toHaveURL(/\/lots\/.+/);
    await expect(page.locator('h1')).toContainText(keyword);
  });
});
