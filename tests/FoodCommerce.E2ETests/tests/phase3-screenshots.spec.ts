import { expect, test } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';
import { open, signInSuccessfully } from './support';

const testsDir = path.dirname(fileURLToPath(import.meta.url));
const OUT =
  process.env['PHASE3_SCREENSHOT_DIR'] ?? path.join(testsDir, '..', 'screenshots', 'phase3');

const ADMIN_EMAIL = 'admin@jaadi.test';
const ADMIN_PASSWORD = 'Admin&Pickle2026';

test.beforeAll(() => {
  fs.mkdirSync(OUT, { recursive: true });
});

test.describe('Phase 3 screenshots', () => {
  test('capture product and admin surfaces', async ({ page }, testInfo) => {
    test.setTimeout(120_000);
    const project = testInfo.project.name;
    const shot = (name: string) => path.join(OUT, `${project}-${name}.png`);

    await open(page, '/products/avakaya-mango-pickle');
    await expect(page.getByTestId('product-detail')).toBeVisible();
    await page.screenshot({ path: shot('product-detail') });

    await open(page, '/auth/login?returnUrl=%2Fadmin');
    await signInSuccessfully(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await expect(page).toHaveURL(/\/admin/);
    await expect(page.getByTestId('admin-shell')).toBeVisible({ timeout: 60_000 });
    const dashboard = page.locator('jp-admin-dashboard');
    await expect(dashboard).toBeAttached({ timeout: 60_000 });
    await expect(dashboard.getByRole('heading', { name: 'Dashboard' })).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId('admin-dashboard')).toBeVisible({ timeout: 30_000 });
    await page.screenshot({ path: shot('admin-dashboard') });
  });
});