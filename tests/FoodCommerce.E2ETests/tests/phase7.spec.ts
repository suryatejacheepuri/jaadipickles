import { expect, test } from '@playwright/test';
import { open } from './support';

test.describe('Phase 7 SEO', () => {
  test('public product page has canonical, Open Graph and JSON-LD in server HTML', async ({ page }) => {
    const response = await page.goto('/products/avakaya-mango-pickle');
    expect(response?.status()).toBe(200);

    const html = await page.content();
    expect(html).toContain('rel="canonical"');
    expect(html).toContain('property="og:title"');
    expect(html).toContain('property="og:image"');
    expect(html).toContain('application/ld+json');
    expect(html).toContain('"@type":"Product"');
    expect(html).toContain('"@type":"BreadcrumbList"');

    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', /index, follow/);
  });

  test('cart and checkout are noindex', async ({ page }) => {
    await open(page, '/cart');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', 'noindex, nofollow');

    await open(page, '/auth/login');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', 'noindex, nofollow');
  });

  test('robots.txt disallows private areas and advertises sitemap', async ({ request }) => {
    const robots = await request.get('/robots.txt');
    expect(robots.ok()).toBeTruthy();
    const body = await robots.text();
    expect(body).toContain('Disallow: /admin');
    expect(body).toContain('Disallow: /cart');
    expect(body).toContain('Sitemap:');
  });

  test('sitemap.xml includes catalogue URLs when API is available', async ({ request }) => {
    const sitemap = await request.get('/sitemap.xml');
    if (sitemap.status() === 503) {
      test.skip(true, 'Sitemap requires storefront API');
    }
    expect(sitemap.ok()).toBeTruthy();
    const xml = await sitemap.text();
    expect(xml).toContain('<urlset');
    expect(xml).toContain('/products/avakaya-mango-pickle');
    expect(xml).toContain('/categories/pickles');
  });
});