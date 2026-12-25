import { test } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { open } from './support';

const MEDIA_DIR = process.env.PHASE4_MEDIA_DIR ?? '/tmp/phase4-media';

test.beforeAll(() => {
  fs.mkdirSync(MEDIA_DIR, { recursive: true });
});

test.describe('Phase 4 screenshots', () => {
  test('cart page', async ({ page }, testInfo) => {
    await open(page, '/products/avakaya-mango-pickle');
    await page.getByRole('button', { name: 'Add to cart' }).click();
    await page.goto('/cart');
    await page.waitForLoadState('networkidle');
    const file = path.join(MEDIA_DIR, `cart-${testInfo.project.name}.png`);
    await page.screenshot({ path: file, fullPage: true });
  });
});