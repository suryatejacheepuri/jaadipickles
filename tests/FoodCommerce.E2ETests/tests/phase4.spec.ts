import { expect, test } from '@playwright/test';
import { open } from './support';

const ADMIN_EMAIL = 'admin@jaadi.test';
const ADMIN_PASSWORD = 'Admin&Pickle2026';

test.describe('Phase 4 cart and realtime', () => {
  test.describe.configure({ timeout: 60_000 });

  test('add to cart and view bag totals on desktop', async ({ page }) => {
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.getByTestId('header-cart').click();
    await expect(page.getByTestId('cart-layout')).toBeVisible();
    await expect(page.getByTestId('cart-grand-total')).not.toHaveText('₹0.00');
  });

  test('cart quantity controls update line totals', async ({ page }) => {
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.getByTestId('header-cart').click();
    await expect(page.getByTestId('cart-layout')).toBeVisible({ timeout: 60_000 });
    const before = await page.getByTestId('cart-grand-total').innerText();
    await page.getByLabel('Increase quantity').click();
    await expect(page.getByTestId('cart-line-qty')).toHaveText('2');
    await expect(page.getByTestId('cart-grand-total')).not.toHaveText(before);
  });

  test('cart line shows server-side unit price', async ({ page }) => {
    await open(page, '/products/avakaya-mango-pickle');
    const price = await page.getByTestId('product-price').innerText();
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.getByTestId('header-cart').click();
    await expect(page.getByTestId('cart-layout')).toBeVisible({ timeout: 60_000 });
    await expect(page.getByTestId('cart-line-total')).toContainText(price.replace(/[^\d₹,.]/g, '').slice(0, 4), {
      timeout: 15_000,
    });
  });
});