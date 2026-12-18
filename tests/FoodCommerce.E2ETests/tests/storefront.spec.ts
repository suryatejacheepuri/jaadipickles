import { expect, test, type Page } from '@playwright/test';
import { open, openClient } from './support';

async function stubJson(page: Page, urlPart: string, body: unknown, status = 200) {
  await page.route(`**${urlPart}**`, (route) =>
    route.fulfill({
      status,
      contentType: 'application/json',
      body: JSON.stringify(body),
    }),
  );
}

test.describe('Storefront happy paths', () => {
  test('homepage shows hero and product rails', async ({ page }) => {
    await open(page, '/');
    await expect(page.getByRole('heading', { name: /Shop by category/i })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Bestsellers', exact: true })).toBeVisible();
  });

  test('shop lists products and supports search', async ({ page }) => {
    await open(page, '/shop');
    await expect(page.getByTestId('shop-grid')).toBeVisible();
    await page.getByTestId('shop-search').fill('mango');
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByTestId('shop-count')).toContainText('shown');
  });

  test('category discovery links to filtered shop', async ({ page }) => {
    await open(page, '/categories/pickles');
    await expect(page.getByRole('heading', { level: 1 })).toContainText(/pickles/i);
    await page.getByTestId('category-shop-link').click();
    await expect(page).toHaveURL(/\/shop\?/);
  });
});

test.describe('Storefront edge cases', () => {
  test('empty catalog homepage still renders shell', async ({ page }) => {
    await stubJson(page, '/api/v1/storefront/navigation', []);
    await stubJson(page, '/api/v1/storefront/homepage', {
      heroBanners: [],
      promoBanners: [],
      featuredCategories: [],
      bestsellers: [],
      newArrivals: [],
      trending: [],
      recommended: [],
      specialOffers: [],
      regionalCollections: [],
      brandStory: { eyebrow: 'Our story', heading: 'Test', body: 'Body', imageUrl: null, imageAlt: 'Alt' },
      testimonials: [],
    });
    await openClient(page, '/');
    await expect(page.locator('jp-site-shell')).toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole('heading', { name: 'Test' })).toBeVisible({ timeout: 15_000 });
  });

  test('no search hits shows empty state', async ({ page }) => {
    await open(page, '/shop');
    await page.getByTestId('shop-search').fill('zzzz-no-product-jaadi');
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByTestId('shop-empty')).toBeVisible();
  });

  test('invalid client price range shows alert', async ({ page }) => {
    await open(page, '/shop');
    const min = page.getByLabel('Min price (₹)');
    const max = page.getByLabel('Max price (₹)');
    await min.click();
    await min.pressSequentially('900', { delay: 30 });
    await max.click();
    await max.pressSequentially('100', { delay: 30 });
    await max.press('Tab');
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByText(/Minimum price cannot be greater than maximum price/i)).toBeVisible({
      timeout: 15_000,
    });
  });

  test('out of stock filter hides ribbon pakoda', async ({ page }) => {
    await open(page, '/shop?q=ribbon');
    await expect(page.getByRole('link', { name: 'Ribbon Pakoda', exact: true }).first()).toBeVisible();
    await page.getByLabel('In stock only').check();
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByTestId('shop-empty')).toBeVisible();
  });

  test('pagination load more increases grid size', async ({ page }) => {
    await open(page, '/shop');
    const loadMore = page.getByTestId('shop-load-more');
    if (!(await loadMore.isVisible())) {
      test.skip(true, 'Seeded catalogue fits on the first page (page size 12).');
    }
    const before = await page.getByTestId('shop-grid').locator('jp-product-card').count();
    await loadMore.click();
    await expect
      .poll(async () => page.getByTestId('shop-grid').locator('jp-product-card').count())
      .toBeGreaterThan(before);
  });

  test('mobile nav opens and closes', async ({ page }, testInfo) => {
    test.skip(testInfo.project.name !== 'mobile', 'Mobile project only');
    await open(page, '/');
    await page.getByTestId('mobile-menu-open').click();
    await expect(page.getByTestId('mobile-nav')).toBeVisible();
    await page.getByTestId('mobile-nav').getByRole('button', { name: 'Close menu' }).click();
    await expect(page.getByTestId('mobile-nav')).toHaveAttribute('aria-hidden', 'true');
  });

  test('homepage server error shows retry', async ({ page }) => {
    await stubJson(page, '/api/v1/storefront/navigation', []);
    await stubJson(page, '/api/v1/storefront/homepage', { title: 'Server error' }, 500);
    await openClient(page, '/');
    await expect(page.getByRole('button', { name: /Try again/i })).toBeVisible({ timeout: 15_000 });
  });
});