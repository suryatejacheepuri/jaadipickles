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
  { tag: 'phone-375', width: 375, height: 812 },
  { tag: 'phone-390', width: 390, height: 844 },
  { tag: 'phone-414', width: 414, height: 896 },
  { tag: 'laptop-1280', width: 1280, height: 800 },
  { tag: 'laptop-1440', width: 1440, height: 900 },
  { tag: 'laptop-1920', width: 1920, height: 1080 },
];

const staticRoutes = [
  { path: '/auth/login', name: 'login', wait: 'Sign in to Jaadi' },
  { path: '/auth/signup', name: 'signup', wait: 'Create your account' },
  { path: '/', name: 'home', wait: 'Shop by category' },
  { path: '/shop', name: 'shop', wait: 'All products' },
  { path: '/products/avakaya-mango-pickle', name: 'product', wait: 'Avakaya Mango Pickle' },
  { path: '/about', name: 'about', wait: 'Heritage recipes' },
];

async function loadAllCatalogImages(page) {
  await page.evaluate(async () => {
    const step = Math.max(320, Math.floor(window.innerHeight * 0.85));
    for (let y = 0; y < document.body.scrollHeight; y += step) {
      window.scrollTo(0, y);
      await new Promise((r) => setTimeout(r, 120));
    }
    window.scrollTo(0, 0);
  });
}

async function waitForCatalogImages(page) {
  await loadAllCatalogImages(page);
  await page.waitForFunction(
    () => {
      const hosts = document.querySelectorAll('jp-catalog-image');
      if (!hosts.length) return true;
      return [...hosts].every((host) => {
        const img = host.querySelector('img');
        if (!img) {
          return (
            host.classList.contains('jp-catalog-image--empty') ||
            host.classList.contains('jp-catalog-image--failed')
          );
        }
        return img.complete && img.naturalWidth > 0;
      });
    },
    { timeout: 90000 },
  );
  await page.waitForFunction(
    () => {
      const broken = document.querySelectorAll('img');
      return [...broken].every((img) => {
        if (!img.getAttribute('src')) return true;
        return img.complete && img.naturalWidth > 0;
      });
    },
    { timeout: 15000 },
  ).catch(() => {});
}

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
    await waitForCatalogImages(page);
    await page.waitForTimeout(400);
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
  await waitForCatalogImages(page);
  await page.waitForTimeout(400);
  await page.screenshot({
    path: join(outDir, `cart-${vp.tag}.png`),
    fullPage: true,
  });

  await context.close();
}
await browser.close();
console.log('done', outDir);