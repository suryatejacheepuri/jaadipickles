import { expect, test } from '@playwright/test';
import { open } from './support';

test.describe('storefront', () => {
  test('homepage loads catalogue sections from the API', async ({ page }) => {
    await open(page, '/');

    await expect(page.getByRole('link', { name: 'Jaadi Pickles home' })).toBeVisible();
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Shop by category' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Bestsellers' })).toBeVisible();
    await expect(page.getByText('Avakaya Mango Pickle')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Newsletter' })).toBeVisible();
  });

  test('shop lists products and supports search', async ({ page }) => {
    await open(page, '/shop');
    await expect(page.getByRole('heading', { name: 'All products' })).toBeVisible();
    await expect(page.getByText('Avakaya Mango Pickle')).toBeVisible();

    await page.getByTestId('shop-search').fill('murukku');
    await page.getByRole('button', { name: 'Apply filters' }).click();
    await expect(page.getByText('Rice Flour Murukku')).toBeVisible({ timeout: 10_000 });
  });

  test('mobile navigation opens categories and reaches shop', async ({ page }, testInfo) => {
    test.skip(testInfo.project.name !== 'mobile', 'Mobile project only');
    await open(page, '/');

    await page.getByRole('button', { name: 'Open menu' }).click();
    await expect(page.getByRole('navigation', { name: 'Mobile menu' })).toBeVisible();

    await page.getByRole('navigation', { name: 'Mobile menu' }).getByRole('link', { name: 'Shop' }).click();
    await expect(page).toHaveURL(/\/shop/);
    await expect(page.getByRole('heading', { name: 'All products' })).toBeVisible();
  });
});