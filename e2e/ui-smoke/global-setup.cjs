// Logs in once with the seeded development Admin and stores the cookie for every test.
const { chromium } = require('@playwright/test');
const fs = require('node:fs');
module.exports = async config => {
  const baseURL = config.projects[0].use.baseURL;
  fs.mkdirSync('.auth', { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage();
  await page.goto(`${baseURL}/Account/Login`);
  await page.fill('input[name="Email"]', process.env.E2E_EMAIL || 'admin@factory.local');
  await page.fill('input[name="Password"]', process.env.E2E_PASSWORD || 'Factory-Dev!2026');
  await Promise.all([page.waitForURL(u => !u.pathname.startsWith('/Account/Login')), page.click('button[type="submit"]')]);
  await page.context().storageState({ path: '.auth/admin.json' });
  await browser.close();
};
