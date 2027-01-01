import { expect, test } from '@playwright/test';
import {
  expectRefreshCookieCleared,
  newCustomer,
  open,
  PASSWORD,
  signIn,
  signUp,
  waitForAuthRefresh,
} from './support';

test.describe('authentication', () => {
  test('a new customer can sign up, see their account, and sign out', async ({ page, context }) => {
    const customer = newCustomer();
    await signUp(page, customer);

    const cookies = await context.cookies();
    const refresh = cookies.find((c) => c.name === '__Secure-jp_refresh');
    expect(refresh, 'refresh cookie is set').toBeDefined();
    expect(refresh?.httpOnly).toBe(true);
    expect(refresh?.secure).toBe(true);
    // E2E serves the SPA on :4200 and the API on :5080, so Development enables CORS and SameSite=None.
    expect(refresh?.sameSite).toBe('None');
    expect(refresh?.path).toBe('/api/v1/auth');

    await page.getByRole('link', { name: 'View my account' }).click();
    await expect(page.getByRole('heading', { name: 'Your details' })).toBeVisible();
    await expect(page.getByText(customer.email, { exact: true })).toBeVisible();
    await expect(page.getByText('Please verify your email')).toBeVisible();

    const storage = await page.evaluate(() => JSON.stringify({ ...localStorage, ...sessionStorage }));
    expect(storage).not.toMatch(/eyJ/);

    const logoutResponse = page.waitForResponse(
      (r) => r.request().method() === 'POST' && r.url().includes('/auth/logout'),
    );
    await page.getByRole('button', { name: 'Sign out' }).click();
    await logoutResponse;
    await expect(page).toHaveURL('/');
    await expectRefreshCookieCleared(context);

    await page.goto('/account');
    await expect(page).toHaveURL(/\/auth\/login\?returnUrl=%2Faccount/);
  });

  test('the session survives a page reload via the refresh cookie', async ({ page }) => {
    test.setTimeout(90_000);
    await signUp(page, newCustomer());
    await page.getByRole('link', { name: 'View my account' }).click();
    await expect(page.getByRole('heading', { name: 'Your details' })).toBeVisible({ timeout: 15_000 });

    await page.reload();
    await waitForAuthRefresh(page);
    await expect(page.getByRole('heading', { name: 'Your details' })).toBeVisible({ timeout: 30_000 });
  });

  test('sign in returns to the page that required it', async ({ page, context }) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await page.getByRole('link', { name: 'View my account' }).click();
    await page.getByRole('button', { name: 'Sign out' }).click();
    await expect(page).toHaveURL('/');
    await context.clearCookies();

    await open(page, '/account');
    await expect(page).toHaveURL(/returnUrl/);
    await signIn(page, customer.email);
    await expect(page).toHaveURL('/account');
    await expect(page.getByText(customer.email, { exact: true })).toBeVisible();
  });

  test('wrong credentials show one generic message and clear the password', async ({ page }) => {
    await open(page, '/auth/login');
    await signIn(page, `nobody.${Date.now()}@example.com`, 'Wrong&Password1', { waitUntilSignedIn: false });

    await expect(page.getByRole('alert')).toContainText('incorrect');
    await expect(page.getByLabel('Password', { exact: true })).toHaveValue('');
  });

  test('client-side validation explains every problem before submitting', async ({ page }) => {
    await open(page, '/auth/signup');
    await page.getByLabel('Mobile number').fill('12345');
    await page.getByLabel('Password', { exact: true }).fill('short');
    await page.getByRole('button', { name: 'Create account' }).click();

    await expect(page.getByText('Full name is required.')).toBeVisible();
    await expect(page.getByText('Email is required.')).toBeVisible();
    await expect(page.getByText('Enter a valid 10-digit Indian mobile number.')).toBeVisible();
    await expect(page.getByLabel('Full name')).toBeFocused();
  });

  test('registering an existing email shows the server error on the email field', async ({ page }) => {
    const customer = newCustomer();
    await signUp(page, customer);
    await page.getByRole('link', { name: 'View my account' }).click();
    await page.getByRole('button', { name: 'Sign out' }).click();
    await expect(page).toHaveURL('/');

    await signUp(page, customer).catch(() => undefined);
    await expect(page.getByLabel('Email address')).toHaveAttribute('aria-invalid', 'true');
    await expect(page.getByText('An account with this email already exists.')).toBeVisible();
  });

  test('forgot password always confirms without revealing whether the account exists', async ({ page }) => {
    await open(page, '/auth/login');
    await page.getByRole('link', { name: 'Forgot password?' }).click();
    await expect(page.getByRole('heading', { name: 'Forgot your password?' })).toBeVisible();
    await page.getByLabel('Email address').fill(`nobody.${Date.now()}@example.com`);
    await page.getByRole('button', { name: 'Send reset link' }).click();
    await expect(page.getByRole('heading', { name: 'Check your inbox' })).toBeVisible();
  });

  test('signed-in customers are kept away from the sign-in screen', async ({ page }) => {
    test.setTimeout(90_000);
    await signUp(page, newCustomer());
    await open(page, '/auth/login');
    await waitForAuthRefresh(page);
    await expect(page).toHaveURL('/', { timeout: 30_000 });
    await expect(page.getByRole('heading', { name: /Welcome back, Asha/ })).toBeVisible({ timeout: 15_000 });
  });

  test('password strength feedback updates as the customer types', async ({ page }) => {
    await open(page, '/auth/signup');
    const password = page.getByLabel('Password', { exact: true });
    await password.fill('mango');
    await expect(page.getByText(/Password strength:/)).toBeVisible();
    await page.getByText('View password requirements').click();
    await expect(page.getByText('Uppercase letter')).toBeVisible();
    await password.fill(PASSWORD);
    await expect(page.getByText(/ready to use/)).toBeVisible();
  });
});
