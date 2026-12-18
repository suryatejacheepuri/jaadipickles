import { expect, test } from '@playwright/test';
import { open, openAdmin, signIn } from './support';

const ADMIN_EMAIL = 'admin@jaadi.test';
const ADMIN_PASSWORD = 'Admin&Pickle2026';

test.describe('Phase 3 product detail and admin', () => {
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
    test.setTimeout(90_000);
    await open(page, '/auth/login');
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await expect(page.getByText(/Welcome back, Jaadi/i)).toBeVisible({ timeout: 15_000 });
    await openAdmin(page, '/admin');
    await expect(page).toHaveURL(/\/admin/);
    await expect(page.getByTestId('admin-dashboard')).toBeVisible({ timeout: 60_000 });
    await openAdmin(page, '/admin/products');
    await expect(page.getByTestId('admin-products')).toBeVisible();
    await page.getByRole('link', { name: 'Pricing' }).first().click();
    await expect(page.getByTestId('admin-pricing')).toBeVisible();
    await openAdmin(page, '/admin/categories');
    await expect(page.getByTestId('admin-categories')).toBeVisible();
    await openAdmin(page, '/admin/banners');
    await expect(page.getByTestId('admin-banners')).toBeVisible();
  });
});