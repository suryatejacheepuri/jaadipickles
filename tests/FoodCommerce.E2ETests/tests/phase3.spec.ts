import { expect, test } from '@playwright/test';
import { open, signInAsAdmin } from './support';

const ADMIN_EMAIL = 'admin@jaadi.test';
const ADMIN_PASSWORD = 'Admin&Pickle2026';

test.describe('Phase 3 product detail and admin', () => {
  test.describe.configure({ timeout: 120_000 });

  test('product detail shows variants and food attributes', async ({ page }) => {
    await open(page, '/products/avakaya-mango-pickle');
    await expect(page.getByTestId('product-detail')).toBeVisible();
    await expect(page.getByTestId('product-price')).toBeVisible();
    await expect(page.getByTestId('variant-JP-AVAKAYA-250')).toBeVisible();
    await page.getByTestId('variant-JP-AVAKAYA-1KG').click();
    await expect(page.getByTestId('product-price')).toContainText('399');
    await expect(page.getByText('Spice level')).toBeVisible();
  });

  test('admin dashboard and pricing screens', async ({ page }) => {
    await signInAsAdmin(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await page.locator('aside.admin-nav').getByRole('link', { name: 'Products' }).click();
    await expect(page.getByTestId('admin-products')).toBeVisible({ timeout: 60_000 });
    await page.locator('aside.admin-nav').getByRole('link', { name: 'Pricing' }).click();
    await expect(page.getByTestId('admin-pricing')).toBeVisible({ timeout: 60_000 });
    await page.locator('aside.admin-nav').getByRole('link', { name: 'Categories' }).click();
    await expect(page.getByTestId('admin-categories')).toBeVisible({ timeout: 60_000 });
    await page.locator('aside.admin-nav').getByRole('link', { name: 'Banners' }).click();
    await expect(page.getByTestId('admin-banners')).toBeVisible({ timeout: 60_000 });
  });
});