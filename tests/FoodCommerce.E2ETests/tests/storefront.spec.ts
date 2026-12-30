import { expect, test } from '@playwright/test';
import { open, openShopFilters } from './support';

test.describe('Storefront happy paths', () => {
  test('homepage shows hero and product rails', async ({ page }) => {
    await open(page, '/');
    await expect(page.getByRole('heading', { name: /Shop by category/i })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Bestsellers', exact: true })).toBeVisible();
  });

  test('shop lists products and supports search', async ({ page }) => {
    await open(page, '/shop');
    await expect(page.getByTestId('shop-grid')).toBeVisible();
    await openShopFilters(page);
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
  test('homepage renders brand story from seeded catalog', async ({ page }) => {
    await open(page, '/');
    await expect(page.locator('jp-site-shell')).toBeVisible();
    await expect(
      page.getByRole('heading', { name: 'Small batches from home kitchens, bottled with care' }),
    ).toBeVisible();
  });

  test('no search hits shows empty state', async ({ page }) => {
    await open(page, '/shop');
    await openShopFilters(page);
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

  test('contact form submits and shows success after server accepts', async ({ page }) => {
    await open(page, '/contact');
    await page.getByTestId('contact-name').fill('Asha Rao');
    await page.getByTestId('contact-email').fill(`contact.e2e.${Date.now()}@example.com`);
    await page.getByTestId('contact-message').fill('I would like to ask about bulk gifting orders for this festival season.');
    await page.getByTestId('contact-submit').click();
    await expect(page.getByTestId('contact-success')).toBeVisible();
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
});