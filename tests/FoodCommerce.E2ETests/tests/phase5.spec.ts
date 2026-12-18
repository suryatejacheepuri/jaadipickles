import { expect, test } from '@playwright/test';
import { newCustomer, open, signUp, PASSWORD } from './support';

test.describe('Phase 5 checkout', () => {
  test('authenticated checkout with simulated payment', async ({ page }) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.goto('/cart');
    await page.getByTestId('cart-checkout').click();
    await expect(page.getByTestId('checkout-layout')).toBeVisible();
    await page.getByLabel('Address line 1').fill('42 Pickle Street');
    await page.getByLabel('City').fill('Hyderabad');
    await page.getByLabel('PIN code').fill('500032');
    await page.getByTestId('checkout-pay').click();
    await expect(page.getByTestId('checkout-success')).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId('complete-order-number')).not.toBeEmpty();
  });

  test('checkout requires sign-in', async ({ page, context }) => {
    await context.clearCookies();
    await page.goto('/checkout');
    await page.waitForURL(/\/auth\/login/, { timeout: 15_000 });
    await expect(page.getByRole('heading', { name: 'Sign in to Jaadi' })).toBeVisible();
  });
});