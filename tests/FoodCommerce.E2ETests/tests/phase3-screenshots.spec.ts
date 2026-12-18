import { expect, test } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { expectSignedInHome, open, openAdmin, screenshotDir, signIn, waitForAdminDashboard } from './support';

const OUT = screenshotDir('PHASE3_SCREENSHOT_DIR', 'phase3');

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

    await open(page, '/auth/login');
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD);
    await expectSignedInHome(page);
    await openAdmin(page, '/admin');
    await waitForAdminDashboard(page);
    await page.screenshot({ path: shot('admin-dashboard') });
  });
});