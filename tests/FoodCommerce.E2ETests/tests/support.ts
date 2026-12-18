import { expect, Page } from '@playwright/test';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const testsDir = join(fileURLToPath(import.meta.url), '..');

export const PASSWORD = 'Mango&Chilli42';

export interface TestCustomer {
  fullName: string;
  email: string;
  mobile: string;
}

export function newCustomer(): TestCustomer {
  const id = `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 7)}`;
  const mobile = `9${Math.floor(Math.random() * 1e9).toString().padStart(9, '0')}`;
  return { fullName: 'Asha Rao', email: `e2e.${id}@example.com`, mobile };
}

/**
 * Navigates and waits for lazy chunks to load and hydration to finish. Typing into a server-rendered
 * form before hydration is a known gap (see docs/IMPLEMENTATION_STATUS.md).
 */
export async function open(page: Page, url: string): Promise<void> {
  await page.goto(url, { waitUntil: 'load' });
  try {
    await page.waitForLoadState('networkidle', { timeout: 4_000 });
  } catch {
    // Commerce SignalR keeps connections open; load is enough for hydration.
  }
}

const ADMIN_NAV: Record<`/admin${string}`, string> = {
  '/admin': 'Dashboard',
  '/admin/categories': 'Categories',
  '/admin/products': 'Products',
  '/admin/pricing': 'Pricing',
  '/admin/banners': 'Banners',
  '/admin/orders': 'Orders',
};

const API_CSRF_HEADER = { 'X-Requested-With': 'JaadiPickles' };

/** Establish an admin session via the API, then load the client-only admin shell in the browser. */
export async function signInAdmin(
  page: Page,
  email: string,
  password: string,
  returnPath: `/admin${string}` = '/admin',
): Promise<void> {
  await page.goto('/auth/login', { waitUntil: 'domcontentloaded' });
  const origin = new URL(page.url()).origin;
  const loginRes = await page.request.post(`${origin}/api/v1/auth/login`, {
    data: { email, password },
    headers: { ...API_CSRF_HEADER, 'Content-Type': 'application/json' },
  });
  if (!loginRes.ok()) {
    throw new Error(`Admin login API failed (${loginRes.status()}): ${await loginRes.text()}`);
  }
  const session = (await loginRes.json()) as { user?: { roles?: string[] } };
  const roles = session.user?.roles ?? [];
  if (!roles.some((r) => r === 'Admin' || r === 'CatalogManager' || r === 'OrderManager')) {
    throw new Error(`Admin login missing admin roles: ${JSON.stringify(roles)}`);
  }

  const onDashboard = returnPath === '/admin';
  const dashboardLoad = onDashboard
    ? page.waitForResponse(
        (r) => r.url().includes('/admin/catalog/dashboard') && r.request().method() === 'GET',
        { timeout: 60_000 },
      )
    : null;

  await page.goto(returnPath, { waitUntil: 'load' });
  await expect(page).toHaveURL(
    (url) => {
      const path = url.pathname;
      return path === returnPath || path.startsWith(`${returnPath}/`);
    },
    { timeout: 30_000 },
  );
  await expect(page.locator('jp-admin-layout')).toBeVisible({ timeout: 60_000 });
  await expect(
    page.locator('aside[aria-label="Administration"]').getByRole('link', { name: 'Dashboard' }),
  ).toBeVisible({ timeout: 30_000 });

  if (onDashboard && dashboardLoad) {
    const dashboardResponse = await dashboardLoad;
    expect(dashboardResponse.ok()).toBeTruthy();
  }
}

/** Move between admin screens without a full reload. Caller must already be signed in as admin. */
export async function navigateAdmin(page: Page, path: `/admin${string}`): Promise<void> {
  const label = ADMIN_NAV[path];
  if (!label) {
    throw new Error(`Unknown admin path: ${path}`);
  }

  await page.locator('aside[aria-label="Administration"]').getByRole('link', { name: label }).click();
  await expect(page).toHaveURL(path, { timeout: 15_000 });
}

/** Sets a reactive-form control value and emits the input events Angular listens for. */
export async function setReactiveControl(page: Page, controlName: string, value: string): Promise<void> {
  const input = page.locator(`input[formcontrolname="${controlName}"]`);
  await input.evaluate((el, v) => {
    const field = el as HTMLInputElement;
    field.focus();
    field.value = v;
    field.dispatchEvent(new InputEvent('input', { bubbles: true, data: v, inputType: 'insertText' }));
    field.dispatchEvent(new Event('change', { bubbles: true }));
  }, value);
}

/** Client navigation from a storefront shell route so Playwright API stubs apply (auth layout has no nav). */
export async function openClient(page: Page, target: '/' | '/shop'): Promise<void> {
  await open(page, '/shop');
  if (target === '/') {
    const desktopHome = page.locator('nav.header__nav').getByRole('link', { name: 'Home', exact: true });
    if (await desktopHome.isVisible()) {
      await desktopHome.click();
    } else {
      await page.getByTestId('mobile-menu-open').click();
      await page.getByTestId('mobile-nav').getByRole('link', { name: 'Home', exact: true }).click();
    }
    await expect(page.locator('jp-home-page')).toBeVisible();
  } else {
    await expect(page.getByTestId('shop-filters')).toBeVisible();
  }
  try {
    await page.waitForLoadState('networkidle', { timeout: 4_000 });
  } catch {
    // see open()
  }
}

export async function signUp(page: Page, customer: TestCustomer): Promise<void> {
  await open(page, '/auth/signup');
  await page.getByLabel('Full name').fill(customer.fullName);
  await page.getByLabel('Email address').fill(customer.email);
  await page.getByLabel('Mobile number').fill(customer.mobile);
  await page.getByLabel('Password', { exact: true }).fill(PASSWORD);
  await page.getByLabel('Confirm password').fill(PASSWORD);
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page.getByRole('heading', { name: 'Welcome to Jaadi, Asha.' })).toBeVisible();
}

export async function signIn(
  page: Page,
  email: string,
  password = PASSWORD,
  options: { waitUntilSignedIn?: boolean } = {},
): Promise<void> {
  const waitUntilSignedIn = options.waitUntilSignedIn ?? true;
  const loginUrl = page.url().includes('/auth/login') ? page.url() : null;
  await page.context().clearCookies();
  if (loginUrl) {
    await page.goto(loginUrl, { waitUntil: 'load' });
  } else {
    await open(page, '/auth/login');
  }
  await page.evaluate(() => {
    localStorage.clear();
    sessionStorage.clear();
  });
  await expect(page.getByLabel('Email address')).toBeVisible();
  await page.getByLabel('Email address').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  const loginResponse = page.waitForResponse(
    (r) => r.url().includes('/api/v1/auth/login') && r.request().method() === 'POST',
    { timeout: 30_000 },
  );
  await page.getByRole('button', { name: 'Sign in' }).click();
  const response = await loginResponse;
  if (!response.ok()) {
    const body = await response.text();
    if (waitUntilSignedIn) {
      throw new Error(`Sign-in API failed (${response.status()}): ${body}`);
    }
    return;
  }
  if (waitUntilSignedIn) {
    const leftAuth = await page
      .waitForURL((url) => !url.pathname.startsWith('/auth'), { timeout: 30_000 })
      .then(() => true)
      .catch(() => false);
    if (!leftAuth) {
      await expect(page.getByRole('alert')).not.toBeVisible();
      await page.waitForURL((url) => !url.pathname.startsWith('/auth'), { timeout: 5_000 });
    }
  }
}

export async function expectSignedInHome(page: Page, firstName = 'Jaadi'): Promise<void> {
  await expect(page.getByText(new RegExp(`Welcome back, ${firstName}`, 'i'))).toBeVisible({ timeout: 15_000 });
}

export async function waitForAdminDashboard(page: Page): Promise<void> {
  await expect(page.getByTestId('admin-dashboard')).toBeVisible({ timeout: 60_000 });
}

export async function waitForAdminOrders(page: Page): Promise<void> {
  await expect(page.getByTestId('admin-orders-search')).toBeVisible({ timeout: 60_000 });
  await expect(page.getByTestId('admin-orders')).toBeVisible({ timeout: 60_000 });
}

export async function signOut(page: Page): Promise<void> {
  await open(page, '/account');
  await page.getByRole('button', { name: 'Sign out' }).click();
  await page.waitForURL((url) => url.pathname === '/' || url.pathname === '');
}

/** Screenshot/media output; CI sets `SCREENSHOT_DIR` (per-phase subdirs under it). */
export function screenshotDir(envKey: string, subdir: string): string {
  const override = process.env[envKey];
  if (override) {
    return override;
  }
  const base = process.env['SCREENSHOT_DIR'] ?? join(testsDir, '..', 'screenshots');
  return join(base, subdir);
}

export async function advanceAdminFulfilmentToShipped(page: Page, trackingNumber: string): Promise<void> {
  for (const status of ['Processing', 'Packed', 'Shipped']) {
    await page.locator('select[name="status"]').selectOption(status);
    if (status === 'Shipped') {
      await page.getByTestId('admin-tracking-number').fill(trackingNumber);
    }
    await page.getByRole('button', { name: 'Save fulfilment' }).click();
    await expect(page.getByText('Fulfilment updated.')).toBeVisible({ timeout: 15_000 });
  }
}