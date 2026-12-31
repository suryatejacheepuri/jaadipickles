import { expect, test } from '@playwright/test';
import { join } from 'node:path';
import { newCustomer, open, PASSWORD } from './support';

// Visual review captures for docs/design/DESIGN_SYSTEM.md acceptance criteria.
const outDir = process.env['SCREENSHOT_DIR'] ?? 'screenshots';

test.describe('auth screens @screenshots', () => {
  test.beforeEach(async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
  });

  const shot = (project: string, name: string) => join(outDir, `${name}-${project}.png`);

  test('login', async ({ page }, info) => {
    await open(page, '/auth/login');
    await page.evaluate(() => document.fonts.ready);
    await expect(page.getByRole('heading', { name: 'Sign in to Jaadi' })).toBeVisible();
    await page.screenshot({ path: shot(info.project.name, 'login'), fullPage: true });

    await page.getByRole('button', { name: 'Sign in' }).click();
    await expect(page.getByText('Email or mobile is required.')).toBeVisible();
    await page.screenshot({ path: shot(info.project.name, 'login-validation'), fullPage: true });
  });

  test('signup', async ({ page }, info) => {
    await open(page, '/auth/signup');
    await page.evaluate(() => document.fonts.ready);
    await expect(page.getByRole('heading', { name: 'Create your account' })).toBeVisible();
    await page.screenshot({ path: shot(info.project.name, 'signup'), fullPage: true });

    const customer = newCustomer();
    await page.getByLabel('Full name').fill(customer.fullName);
    await page.getByLabel('Email address').fill(customer.email);
    await page.getByLabel('Mobile number').fill('98765 43210');
    await page.getByLabel('Password', { exact: true }).fill('Mango&Chi');
    await page.getByLabel('Confirm password').fill('Mango');
    await page.getByLabel('Confirm password').blur();
    await page.screenshot({ path: shot(info.project.name, 'signup-in-progress'), fullPage: true });

    await page.getByLabel('Mobile number').fill(customer.mobile);
    await page.getByLabel('Password', { exact: true }).fill(PASSWORD);
    await page.getByLabel('Confirm password').fill(PASSWORD);
    await page.getByRole('button', { name: 'Create account' }).click();
    await expect(page.getByRole('heading', { name: 'Welcome to Jaadi, Asha.' })).toBeVisible();
    await page.screenshot({ path: shot(info.project.name, 'signup-success'), fullPage: true });
  });
});
