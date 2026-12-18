import { expect, test } from '@playwright/test';
import { navigateAdmin, open, signInAdmin, waitForAdminDashboard } from './support';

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
    test.setTimeout(180_000);
    await signInAdmin(page, ADMIN_EMAIL, ADMIN_PASSWORD, '/admin');
    await waitForAdminDashboard(page);
    await expect(page.getByRole('heading', { name: 'Dashboard', level: 1 })).toBeVisible({ timeout: 15_000 });
    await navigateAdmin(page, '/admin/products');
    await expect(page.getByTestId('admin-products')).toBeVisible();
    await navigateAdmin(page, '/admin/pricing');
    await expect(page.getByTestId('admin-pricing')).toBeVisible({ timeout: 30_000 });
    await navigateAdmin(page, '/admin/categories');
    await expect(page.getByTestId('admin-categories')).toBeVisible();
    await navigateAdmin(page, '/admin/banners');
    await expect(page.getByTestId('admin-banners')).toBeVisible();
  });
});