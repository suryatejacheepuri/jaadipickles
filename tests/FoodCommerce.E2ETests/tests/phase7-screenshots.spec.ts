import { expect, test } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { open } from './support';
import { screenshotPhaseDir } from './screenshot-dir';

const MEDIA_DIR = screenshotPhaseDir('phase7', 'PHASE7_MEDIA_DIR');

test.beforeAll(() => {
  fs.mkdirSync(MEDIA_DIR, { recursive: true });
});

test.describe('Phase 7 screenshots', () => {
  test('homepage, product and shop (SEO public pages)', async ({ page }, testInfo) => {
    await open(page, '/');
    await expect(page.locator('h1').first()).toBeVisible();
    await page.screenshot({
      path: path.join(MEDIA_DIR, `home-${testInfo.project.name}.png`),
      fullPage: true,
    });

    await open(page, '/products/avakaya-mango-pickle');
    await expect(page.getByTestId('product-detail')).toBeVisible();
    await page.screenshot({
      path: path.join(MEDIA_DIR, `product-${testInfo.project.name}.png`),
      fullPage: true,
    });

    await open(page, '/shop');
    await expect(page.getByRole('heading', { name: 'Shop' })).toBeVisible();
    await page.screenshot({
      path: path.join(MEDIA_DIR, `shop-${testInfo.project.name}.png`),
      fullPage: true,
    });
  });
});