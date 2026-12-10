// TASK-060 UI smoke suite + TASK-061 navigation suite (e2e/navigation). Run against a server seeded with `dotnet run -- --seed`:
//   cd e2e && npm install && npx playwright install chromium && npx playwright test
// BASE_URL (default http://localhost:5095), E2E_EMAIL, E2E_PASSWORD can be overridden.
const { defineConfig } = require('@playwright/test');
module.exports = defineConfig({
  testDir: '.',
  testMatch: /(ui-smoke|navigation)[\/\\].*\.spec\.cjs$/,
  timeout: 30_000,
  fullyParallel: true,
  workers: 4,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  globalSetup: require.resolve('./ui-smoke/global-setup.cjs'),
  use: {
    baseURL: process.env.BASE_URL || 'http://localhost:5095',
    storageState: '.auth/admin.json',
    locale: 'ar-EG',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
});
