import { expect, Page } from '@playwright/test';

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

  await open(page, `/auth/login?returnUrl=${encodeURIComponent(returnPath)}`);
  await page.getByLabel('Email address').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  const dashboardLoad = page.waitForResponse(
    (r) => r.url().includes('/admin/catalog/dashboard') && r.request().method() === 'GET',
    { timeout: 60_000 },
  );
  await page.getByRole('button', { name: 'Sign in' }).click();
  await page.waitForURL((url) => !new URL(url).pathname.startsWith('/auth'), { timeout: 30_000 });
  if (!adminPath(new URL(page.url()).pathname)) {
    await page.goto(returnPath);
  }
  await expect(page.locator('jp-admin-layout')).toBeVisible({ timeout: 60_000 });
  await expect(page.getByRole('heading', { name: 'Dashboard', level: 1 })).toBeVisible({ timeout: 15_000 });
  expect((await dashboardLoad).ok()).toBeTruthy();
}

/**
 * Lands on login (light SSR) then client-navigates so API calls happen in the browser and honor
 * Playwright route stubs; full page.goto to data routes would SSR-fetch through the proxy.
 */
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

export async function signIn(page: Page, email: string, password = PASSWORD): Promise<void> {
  if (!page.url().includes('/auth/login')) {
    await open(page, '/auth/login');
  }
  await page.getByLabel('Email address').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Sign in' }).click();
  await Promise.race([
    page.waitForURL((url) => !url.pathname.startsWith('/auth'), { timeout: 30_000 }),
    page.getByRole('alert').waitFor({ state: 'visible', timeout: 30_000 }),
  ]);
}
