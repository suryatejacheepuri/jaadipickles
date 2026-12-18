import { expect, test } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { newCustomer, open, screenshotDir, signUp } from './support';

const MEDIA_DIR = screenshotDir('PHASE5_MEDIA_DIR', 'phase5');

test.beforeAll(() => {
  fs.mkdirSync(MEDIA_DIR, { recursive: true });
});

test.describe('Phase 5 screenshots', () => {
  test.describe.configure({ timeout: 120_000 });

  test('checkout and success', async ({ page }, testInfo) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.getByTestId('header-cart').click();
    await expect(page.getByTestId('cart-layout')).toBeVisible({ timeout: 60_000 });
    await page.getByTestId('cart-checkout').click();
    await expect(page.getByTestId('checkout-layout')).toBeVisible();
    await page.screenshot({
      path: path.join(MEDIA_DIR, `checkout-${testInfo.project.name}.png`),
      fullPage: true,
    });
    await page.getByLabel('Address line 1').fill('42 Pickle Street');
    await page.getByLabel('City').fill('Hyderabad');
    await page.getByLabel('PIN code').fill('500032');
    await page.getByTestId('checkout-pay').click();
    await expect(page.getByTestId('checkout-success')).toBeVisible({ timeout: 30_000 });
    await page.screenshot({
      path: path.join(MEDIA_DIR, `checkout-success-${testInfo.project.name}.png`),
      fullPage: true,
    });
  });
});