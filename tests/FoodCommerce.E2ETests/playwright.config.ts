import { defineConfig, devices } from '@playwright/test';

/**
 * End-to-end tests run against a live stack: Angular dev server (or SSR server) proxying /api to
 * the .NET API, backed by SQL Server. Start both first; see docs/TEST_RESULTS.md.
 */
export default defineConfig({
  testDir: './tests',
  testIgnore: process.env['CI'] ? ['**/*-screenshots.spec.ts', '**/screenshots.spec.ts'] : [],
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env['CI'],
  retries: process.env['CI'] ? 1 : 0,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  use: {
    baseURL: process.env['E2E_BASE_URL'] ?? 'http://localhost:4200',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 } } },
    // CI installs Chromium only; avoid WebKit device presets (e.g. iPad).
    {
      name: 'tablet',
      use: {
        ...devices['Desktop Chrome'],
        viewport: { width: 768, height: 1024 },
        isMobile: true,
        hasTouch: true,
      },
    },
    {
      name: 'mobile',
      use: { ...devices['Desktop Chrome'], viewport: { width: 390, height: 844 }, isMobile: true },
    },
  ],
});