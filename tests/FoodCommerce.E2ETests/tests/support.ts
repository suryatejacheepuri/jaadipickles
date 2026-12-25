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
  await page.goto(url);
  await page.waitForLoadState('networkidle');
}

/** Admin routes keep SignalR open; networkidle may never settle. */
export async function openAdmin(page: Page, url: string): Promise<void> {
  await page.goto(url, { waitUntil: 'domcontentloaded' });
  await page.waitForLoadState('load');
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

export async function signInAsAdmin(
  page: Page,
  email: string,
  password: string,
  returnPath = '/admin',
): Promise<void> {
  const adminPath = (pathname: string) => pathname === returnPath || pathname.startsWith(`${returnPath}/`);
  const loginUrl = `/auth/login?returnUrl=${encodeURIComponent(returnPath)}`;

  await open(page, loginUrl);
  await signIn(page, email, password);
  await expect(page).toHaveURL((url) => adminPath(new URL(url).pathname));
  await expect(page.getByRole('alert')).not.toBeVisible();
  await expect(page.locator('jp-admin-layout')).toBeVisible({ timeout: 60_000 });
  if (returnPath === '/admin') {
    await waitForAdminDashboard(page);
  }
}

/** Client navigation from a storefront shell route so Playwright API stubs apply (auth layout has no nav). */
export async function openClient(page: Page, target: '/' | '/shop'): Promise<void> {
  await open(page, '/shop');
  if (target === '/') {
    await page.locator('a.header__brand').click();
    await expect(page.locator('jp-home-page')).toBeVisible();
  } else {
    await expect(page.getByTestId('shop-filters')).toBeVisible();
  }
  await page.waitForLoadState('networkidle');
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

/** Sign in and land on `returnPath` via client router (keeps the in-memory access token). */
export async function signInTo(page: Page, email: string, password: string, returnPath: string): Promise<void> {
  await page.goto(`/auth/login?returnUrl=${encodeURIComponent(returnPath)}`, { waitUntil: 'domcontentloaded' });
  await signIn(page, email, password);
  await expect(page).toHaveURL((url) => {
    const path = new URL(url).pathname;
    return path === returnPath || path.startsWith(`${returnPath}/`);
  });
}

/** Open the bag via the header link so the guest/cart session is not dropped by a full reload. */
export async function goToCart(page: Page): Promise<void> {
  await page.getByTestId('header-cart').click();
  await expect(page.getByTestId('cart-layout')).toBeVisible({ timeout: 30_000 });
}

/** Waits for a paid order row and opens its detail page. */
export async function openFirstOrderFromHistory(page: Page): Promise<void> {
  const orderCard = page.getByTestId('my-orders').locator('a.orders__card').first();
  await expect(orderCard).toBeVisible({ timeout: 60_000 });
  await orderCard.click();
}

export async function signIn(
  page: Page,
  email: string,
  password = PASSWORD,
  options: { waitUntilSignedIn?: boolean } = {},
): Promise<void> {
  const waitUntilSignedIn = options.waitUntilSignedIn ?? true;
  if (!page.url().includes('/auth/login')) {
    await open(page, '/auth/login');
  }
  await page.getByLabel('Email address').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Sign in' }).click();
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
  await expect(page.getByTestId('admin-orders-search')).toBeVisible({ timeout: 30_000 });
  await expect(page.getByTestId('admin-orders')).toBeVisible({ timeout: 60_000 });
}

export async function signOut(page: Page): Promise<void> {
  await open(page, '/account');
  await page.getByRole('button', { name: 'Sign out' }).click();
  await page.waitForURL((url) => url.pathname === '/' || url.pathname === '');
}

/** Screenshot/media output for agent store locally; CI uses `screenshots/<subdir>` under the test package. */
export function screenshotDir(envKey: string, subdir: string): string {
  return process.env[envKey] ?? join(testsDir, '..', 'screenshots', subdir);
}

export async function advanceAdminFulfilmentToShipped(page: Page, trackingNumber: string): Promise<void> {
  for (const status of ['Processing', 'Packed', 'Shipped']) {
    await page.locator('select[name="status"]').selectOption(status);
    if (status === 'Shipped') {
      await page.getByTestId('admin-tracking-number').fill(trackingNumber);
    }
    await page.getByRole('button', { name: 'Save fulfilment' }).click();
    await expect(page.getByText('Fulfilment updated.')).toBeVisible({ timeout: 30_000 });
  }
}

/** Fills the login form, waits for a successful API response, and leaves the auth screen. */
export async function signInSuccessfully(page: Page, email: string, password: string): Promise<void> {
  await page.getByLabel('Email address').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  const responsePromise = page.waitForResponse(
    (response) => response.url().includes('/api/v1/auth/login') && response.request().method() === 'POST',
  );
  await page.getByRole('button', { name: 'Sign in' }).click();
  const login = await responsePromise;
  expect(login.status()).toBe(200);
  const body = (await login.json()) as { user?: { roles?: string[] } };
  expect(body.user?.roles ?? []).toContain('Admin');
  await page.waitForURL((url) => !url.pathname.startsWith('/auth/login'));
}
