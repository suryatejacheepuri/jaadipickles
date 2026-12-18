import { expect, test } from '@playwright/test';
import { newCustomer, open, signUp, signIn, PASSWORD } from './support';

const ADMIN_EMAIL = 'admin@jaadi.test';
const ADMIN_PASSWORD = 'Admin&Pickle2026';

test.describe('Phase 6 orders', () => {
  test('order success links to my orders and history shows payment', async ({ page }) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.goto('/cart');
    await page.getByTestId('cart-checkout').click();
    await page.getByLabel('Address line 1').fill('42 Pickle Street');
    await page.getByLabel('City').fill('Hyderabad');
    await page.getByLabel('PIN code').fill('500032');
    await page.getByTestId('checkout-pay').click();
    await expect(page.getByTestId('checkout-success')).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId('complete-eta')).toBeVisible();
    await expect(page.getByTestId('my-orders-link')).toBeVisible();
    await page.getByTestId('my-orders-link').click();
    await expect(page.getByTestId('my-orders')).toBeVisible();
    await expect(page.getByTestId('my-orders').locator('a').first()).toBeVisible();
  });

  test('customer order detail after checkout', async ({ page }) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.goto('/cart');
    await page.getByTestId('cart-checkout').click();
    await page.getByLabel('Address line 1').fill('7 Mango Lane');
    await page.getByLabel('City').fill('Hyderabad');
    await page.getByLabel('PIN code').fill('500032');
    await page.getByTestId('checkout-pay').click();
    await expect(page.getByTestId('checkout-success')).toBeVisible({ timeout: 30_000 });
    await page.getByTestId('my-orders-link').click();
    await page.getByTestId('my-orders').locator('a').first().click();
    await expect(page.getByTestId('order-detail')).toBeVisible();
    await expect(page.getByTestId('order-payment-status')).toContainText(/Paid/i);
  });

  test('admin order search and tracking update', async ({ page }) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.goto('/cart');
    await page.getByTestId('cart-checkout').click();
    await page.getByLabel('Address line 1').fill('Admin Flow Road');
    await page.getByLabel('City').fill('Hyderabad');
    await page.getByLabel('PIN code').fill('500032');
    await page.getByTestId('checkout-pay').click();
    await expect(page.getByTestId('complete-order-number')).toBeVisible({ timeout: 30_000 });
    const orderNumber = await page.getByTestId('complete-order-number').innerText();

    await open(page, '/auth/login');
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await open(page, '/admin/orders');
    await expect(page.getByTestId('admin-orders')).toBeVisible();
    await page.getByTestId('admin-orders-search').fill(orderNumber);
    await page.getByRole('button', { name: 'Apply' }).click();
    await page.getByRole('link', { name: orderNumber }).click();
    await expect(page.getByTestId('admin-order-detail')).toBeVisible();
    for (const status of ['Processing', 'Packed', 'Shipped'] as const) {
      await page.locator('select[name="status"]').selectOption(status);
      if (status === 'Shipped') {
        await page.getByTestId('admin-tracking-number').fill('JP-TRACK-99');
      }
      await page.getByRole('button', { name: 'Save fulfilment' }).click();
      await expect(page.getByTestId('admin-order-detail')).toBeVisible();
    }

    await open(page, '/auth/login');
    await signIn(page, customer.email, PASSWORD);
    await open(page, '/account/orders');
    await page.getByTestId('my-orders').locator('a').first().click();
    await expect(page.getByTestId('order-tracking')).toContainText('JP-TRACK-99');
  });
});