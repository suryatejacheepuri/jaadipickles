import { expect, test } from '@playwright/test';
import { navigateAdmin, open, signInSuccessfully } from './support';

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
    test.setTimeout(180_000);
    await open(page, '/auth/login?returnUrl=%2Fadmin');
    await signInSuccessfully(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await expect(page).toHaveURL(/\/admin/);
    await expect(page.getByTestId('admin-shell')).toBeVisible({ timeout: 60_000 });
    const dashboard = page.locator('jp-admin-dashboard');
    await expect(dashboard).toBeAttached({ timeout: 60_000 });
    await expect(dashboard.getByRole('heading', { name: 'Dashboard' })).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId('admin-dashboard')).toBeVisible({ timeout: 30_000 });
    await navigateAdmin(page, '/admin/products');
    const products = page.getByTestId('admin-products');
    await expect(products).toBeVisible({ timeout: 60_000 });
    await expect(page.getByTestId('admin-product-create')).toBeVisible();
    const manageHref = await products.getByTestId('admin-product-manage').first().getAttribute('href');
    expect(manageHref).toMatch(/\/admin\/products\//);
    await open(page, manageHref!);
    await expect(page.getByTestId('admin-product-detail')).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId('admin-product-status')).toBeVisible();
    const pricingHref = await page
      .getByTestId('admin-product-detail')
      .getByRole('link', { name: /Pricing & inventory/i })
      .getAttribute('href');
    expect(pricingHref).toMatch(/\/admin\/pricing\?productId=/);
    await open(page, pricingHref!);
    await expect(page.getByTestId('admin-pricing')).toBeVisible({ timeout: 30_000 });
    const inventory = page.getByTestId('admin-inventory').first();
    await expect(inventory).toBeVisible();
    const onHand = inventory.locator('input').first();
    const current = Number(await onHand.inputValue());
    await onHand.fill(String(current + 1));
    await inventory.getByRole('button', { name: 'Save inventory' }).click();
    await open(page, '/admin/categories');
    await expect(page.getByTestId('admin-categories')).toBeVisible();
    await open(page, '/admin/banners');
    await expect(page.getByTestId('admin-banners')).toBeVisible();
  });
});