import { expect, test, type Page } from '@playwright/test';
import { open } from './support';

const emptyHomepage = {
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
};

/** Angular uses `withFetch()`; stub storefront calls before the app bootstraps. */
async function mockStorefrontFetch(
  page: Page,
  options: { homepage?: unknown; navigation?: readonly unknown[]; homepageStatus?: number },
) {
  await page.addInitScript((opts) => {
    const realFetch = window.fetch.bind(window);
    window.fetch = async (input, init) => {
      const url = typeof input === 'string' ? input : input instanceof Request ? input.url : String(input);
      if (opts.homepage !== undefined && url.includes('/storefront/homepage')) {
        return new Response(JSON.stringify(opts.homepage), {
          status: opts.homepageStatus ?? 200,
          headers: { 'Content-Type': 'application/json' },
        });
      }
      if (opts.navigation !== undefined && url.includes('/storefront/navigation')) {
        return new Response(JSON.stringify(opts.navigation), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        });
      }
      return realFetch(input, init);
    };
  }, options);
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
    await mockStorefrontFetch(page, { homepage: emptyHomepage, navigation: [] });
    await open(page, '/');
    await expect(page.locator('jp-site-shell')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Test' })).toBeVisible();
  });

  test('no search hits shows empty state', async ({ page }) => {
    await open(page, '/shop');
    await page.getByTestId('shop-search').fill('zzzz-no-product-jaadi');
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByTestId('shop-empty')).toBeVisible();
  });

  test('invalid price range shows validation alert', async ({ page }) => {
    await open(page, '/shop?minPrice=900&maxPrice=100');
    await expect(page.getByText('Minimum price cannot be greater than maximum price.')).toBeVisible();
  });

  test('out of stock filter hides ribbon pakoda', async ({ page }) => {
    await open(page, '/shop?q=ribbon-pakoda');
    const grid = page.getByTestId('shop-grid');
    await expect(grid.locator('jp-product-card')).toHaveCount(1);
    await page.getByLabel('In stock only').check();
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByTestId('shop-empty')).toBeVisible();
  });

  test('pagination load more increases grid size', async ({ page }) => {
    await open(page, '/shop');
    const cards = page.getByTestId('shop-grid').locator('jp-product-card');
    const before = await cards.count();
    await expect(page.getByTestId('shop-load-more')).toBeVisible();
    await page.getByTestId('shop-load-more').click();
    await expect.poll(async () => cards.count()).toBeGreaterThan(before);
  });

  test('mobile nav opens and closes', async ({ page }, testInfo) => {
    test.skip(testInfo.project.name !== 'mobile', 'Mobile project only');
    await open(page, '/');
    await page.getByTestId('mobile-menu-open').click();
    const drawer = page.getByTestId('mobile-nav');
    await expect(drawer).toBeVisible();
    await drawer.getByRole('button', { name: 'Close menu' }).click();
    await expect(drawer).toHaveAttribute('aria-hidden', 'true');
  });

  test('homepage server error shows retry', async ({ page }) => {
    await mockStorefrontFetch(page, { homepage: { title: 'Server error' }, homepageStatus: 500 });
    await page.goto('/');
    await page.waitForLoadState('networkidle');
    await expect(page.getByRole('heading', { name: 'We could not load the storefront' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible();
  });
});