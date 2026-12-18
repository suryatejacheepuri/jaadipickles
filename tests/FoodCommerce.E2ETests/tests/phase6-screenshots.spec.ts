import { expect, test } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { newCustomer, open, openAdmin, signOut, signUp, signIn, PASSWORD, screenshotDir } from './support';

const MEDIA_DIR = screenshotDir('PHASE6_MEDIA_DIR', 'phase6');

const ADMIN_EMAIL = 'admin@jaadi.test';
const ADMIN_PASSWORD = 'Admin&Pickle2026';

test.beforeAll(() => {
  fs.mkdirSync(MEDIA_DIR, { recursive: true });
});

test.describe('Phase 6 screenshots', () => {
  test('customer success, orders, admin orders', async ({ page }, testInfo) => {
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
    await page.screenshot({
      path: path.join(MEDIA_DIR, `checkout-success-${testInfo.project.name}.png`),
      fullPage: true,
    });

    await page.getByTestId('my-orders-link').click();
    await expect(page.getByTestId('my-orders')).toBeVisible();
    await page.screenshot({
      path: path.join(MEDIA_DIR, `my-orders-${testInfo.project.name}.png`),
      fullPage: true,
    });

    await page.getByTestId('my-orders').locator('a').first().click();
    await expect(page.getByTestId('order-detail')).toBeVisible();
    await page.screenshot({
      path: path.join(MEDIA_DIR, `order-detail-${testInfo.project.name}.png`),
      fullPage: true,
    });

    await signOut(page);
    await open(page, '/auth/login');
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await expect(page.getByText(/Welcome back, Jaadi/i)).toBeVisible({ timeout: 15_000 });
    await openAdmin(page, '/admin/orders');
    await expect(page.getByTestId('admin-orders')).toBeVisible({ timeout: 30_000 });
    await page.screenshot({
      path: path.join(MEDIA_DIR, `admin-orders-${testInfo.project.name}.png`),
      fullPage: true,
    });
  });
});