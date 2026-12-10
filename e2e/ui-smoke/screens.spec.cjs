// Every screen, at phone / tablet / desktop: loads, no console errors, no failed requests,
// no horizontal page overflow, and the new shell is present.
const { test, expect } = require('@playwright/test');
const routes = require('./routes.cjs');

const widths = [375, 768, 1440];
for (const route of routes) {
  for (const width of widths) {
    test(`${route.name} @${width}`, async ({ browser, baseURL }) => {
      const context = await browser.newContext({ baseURL, viewport: { width, height: 900 }, storageState: route.anonymous ? undefined : '.auth/admin.json' });
      const page = await context.newPage();
      const problems = [];
      page.on('console', m => { if (m.type() === 'error') problems.push(`console: ${m.text()}`); });
      page.on('pageerror', e => problems.push(`pageerror: ${e.message}`));
      page.on('response', r => { if (r.status() >= 400) problems.push(`${r.status()} ${r.url()}`); });
      const res = await page.goto(route.path, { waitUntil: 'networkidle' });
      expect(res.status(), 'HTTP status').toBe(200);
      const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
      expect(overflow, 'horizontal overflow in px').toBeLessThanOrEqual(1);
      expect(problems).toEqual([]);
      if (!route.anonymous) {
        await expect(page.locator('.app-topbar')).toBeVisible();
        await expect(page.locator('h1').first()).toBeVisible();
      }
      await context.close();
    });
  }
}
