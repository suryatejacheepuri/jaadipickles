import { test, expect } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';
import { open } from './support';

const testsDir = path.dirname(fileURLToPath(import.meta.url));
const OUT_DIR =
  process.env['PHASE2_SCREENSHOT_DIR'] ?? path.join(testsDir, '..', 'screenshots', 'phase2');

test.describe('Phase 2 screenshots @screenshots', () => {
  test.beforeAll(() => {
    fs.mkdirSync(OUT_DIR, { recursive: true });
  });

  for (const [name, viewport] of [
    ['desktop', { width: 1440, height: 900 }],
    ['tablet', { width: 768, height: 1024 }],
    ['mobile', { width: 390, height: 844 }],
  ] as const) {
    test(`capture homepage ${name}`, async ({ page }) => {
      await page.setViewportSize(viewport);
      await open(page, '/');
      await expect(page.getByRole('heading', { name: 'Bestsellers', exact: true })).toBeVisible();
      await page.screenshot({ path: path.join(OUT_DIR, `homepage-${name}.png`), fullPage: true });
    });

    test(`capture shop ${name}`, async ({ page }) => {
      await page.setViewportSize(viewport);
      await open(page, '/shop');
      await expect(page.getByTestId('shop-grid')).toBeVisible();
      await page.screenshot({ path: path.join(OUT_DIR, `shop-${name}.png`), fullPage: true });
    });
  }

  test('capture mobile nav open', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await open(page, '/');
    await page.getByTestId('mobile-menu-open').click();
    await expect(page.getByTestId('mobile-nav')).toBeVisible();
    await page.screenshot({ path: path.join(OUT_DIR, 'mobile-nav-open.png'), fullPage: true });
  });
});