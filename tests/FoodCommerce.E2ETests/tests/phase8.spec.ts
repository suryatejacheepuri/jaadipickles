import { expect, test } from '@playwright/test';
import { open } from './support';

test.describe('Phase 8 security surfaces', () => {
  test('public pages send baseline security headers from SSR', async ({ page }) => {
    const response = await page.goto('/');
    expect(response?.status()).toBe(200);
    const headers = response?.headers() ?? {};
    expect(headers['x-content-type-options']).toBe('nosniff');
    expect(headers['x-frame-options']).toBe('DENY');
    expect(headers['content-security-policy']).toContain("default-src 'self'");
  });

  test('anonymous visitors cannot open admin orders API from the browser shell', async ({ page }) => {
    await open(page, '/');
    const result = await page.evaluate(async () => {
      const res = await fetch('/api/v1/admin/orders', { headers: { 'X-Requested-With': 'JaadiPickles' } });
      return res.status;
    });
    expect(result).toBe(401);
  });
});