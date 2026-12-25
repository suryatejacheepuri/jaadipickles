import { chromium } from 'playwright';
import { mkdir, readdir, unlink } from 'node:fs/promises';
import { join } from 'node:path';

const outDir =
  '/cursor/stores/bc-8a01f8e1-de6d-4dec-8da4-f66619edb924/media/design/premium-pass';
await mkdir(outDir, { recursive: true });

for (const f of await readdir(outDir)) {
  if (f.endsWith('.png')) await unlink(join(outDir, f));
}

const viewports = [
  { tag: 'phone-390', width: 390, height: 844 },
  { tag: 'desktop-1440', width: 1440, height: 900 },
];

const staticRoutes = [
  { path: '/auth/login', name: 'login', wait: 'Sign in to Jaadi' },
  { path: '/auth/signup', name: 'signup', wait: 'Create your account' },
  { path: '/', name: 'home', wait: 'Shop by category' },
  { path: '/shop', name: 'shop', wait: 'All products' },
  { path: '/products/avakaya-mango-pickle', name: 'product', wait: 'Avakaya Mango Pickle' },
  { path: '/about', name: 'about', wait: 'Heritage recipes' },
];

const browser = await chromium.launch();
for (const vp of viewports) {
  const context = await browser.newContext({
    viewport: { width: vp.width, height: vp.height },
    reducedMotion: 'reduce',
  });
  const page = await context.newPage();

  for (const route of staticRoutes) {
    await page.goto(`http://127.0.0.1:4200${route.path}`, {
      waitUntil: 'networkidle',
      timeout: 90000,
    });
    await page.evaluate(() => document.fonts.ready);
    await page.getByRole('heading', { name: new RegExp(route.wait, 'i') }).first().waitFor({
      timeout: 60000,
    });
    await page.waitForTimeout(600);
    await page.screenshot({
      path: join(outDir, `${route.name}-${vp.tag}.png`),
      fullPage: true,
    });
  }

  await page.goto('http://127.0.0.1:4200/products/avakaya-mango-pickle', {
    waitUntil: 'networkidle',
  });
  await page.getByRole('button', { name: /Add to cart/i }).click();
  await page.waitForTimeout(800);
  await page.goto('http://127.0.0.1:4200/cart', { waitUntil: 'networkidle' });
  await page.getByRole('heading', { name: 'Your bag', exact: true }).waitFor({
    timeout: 60000,
  });
  await page.waitForTimeout(600);
  await page.screenshot({
    path: join(outDir, `cart-${vp.tag}.png`),
    fullPage: true,
  });

  await context.close();
}
await browser.close();
console.log('done', outDir);