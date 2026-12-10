// Screenshot every route at 375 / 768 / 1440 and record console errors, failed requests,
// HTTP status and horizontal overflow. Usage: SHOT_DIR=../docs/ui-audit/before node ui-smoke/capture.cjs
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('@playwright/test');
const routes = require('./routes.cjs');

const BASE = process.env.BASE_URL || 'http://localhost:5095';
const OUT = path.resolve(__dirname, '..', process.env.SHOT_DIR || '../docs/ui-audit/after');
const EMAIL = process.env.E2E_EMAIL || 'admin@factory.local';
const PASSWORD = process.env.E2E_PASSWORD || 'Factory-Dev!2026';
const WIDTHS = [375, 768, 1440];
const only = process.env.ONLY ? process.env.ONLY.split(',') : null;

(async () => {
  fs.mkdirSync(OUT, { recursive: true });
  const browser = await chromium.launch();
  const auth = await browser.newContext();
  const login = await auth.newPage();
  await login.goto(`${BASE}/Account/Login`);
  await login.fill('input[name="Email"]', EMAIL);
  await login.fill('input[name="Password"]', PASSWORD);
  await Promise.all([login.waitForURL(u => !u.pathname.startsWith('/Account/Login')), login.click('button[type="submit"]')]);
  const state = await auth.storageState();
  await auth.close();

  const results = [];
  for (const route of routes) {
    if (only && !only.includes(route.name)) continue;
    for (const width of WIDTHS) {
      const ctx = await browser.newContext({ viewport: { width, height: width < 768 ? 812 : 900 }, storageState: route.anonymous ? undefined : state });
      const page = await ctx.newPage();
      const consoleErrors = [], failed = [];
      page.on('console', m => { if (m.type() === 'error') consoleErrors.push(m.text().slice(0, 200)); });
      page.on('pageerror', e => consoleErrors.push('pageerror: ' + e.message.slice(0, 200)));
      page.on('requestfailed', r => failed.push(`${r.method()} ${r.url().replace(BASE, '')} ${r.failure()?.errorText}`));
      page.on('response', r => { if (r.status() >= 400) failed.push(`${r.status()} ${r.url().replace(BASE, '')}`); });
      let status = 0;
      try {
        const res = await page.goto(BASE + route.path, { waitUntil: 'networkidle', timeout: 20000 });
        status = res?.status() ?? 0;
        await page.evaluate(() => document.fonts.ready);
      } catch (e) { consoleErrors.push('navigation: ' + e.message.slice(0, 120)); }
      const metrics = await page.evaluate(() => {
        const doc = document.documentElement;
        const wide = [...document.querySelectorAll('body *')].filter(el => { const r = el.getBoundingClientRect(); return r.width > 0 && (r.right > doc.clientWidth + 1 || r.left < -1); })
          .filter(el => !el.closest('.table-responsive,.table-wrap,[data-scroll-x]')).slice(0, 3).map(el => el.tagName.toLowerCase() + (el.className && typeof el.className === 'string' ? '.' + el.className.trim().split(/\s+/).slice(0, 2).join('.') : ''));
        return { overflowX: doc.scrollWidth > doc.clientWidth + 1, scrollWidth: doc.scrollWidth, clientWidth: doc.clientWidth, wide, title: document.title, h1: document.querySelector('h1')?.textContent.trim().slice(0, 60) ?? '', inlineStyles: document.querySelectorAll('main [style]').length };
      }).catch(() => ({}));
      const file = `${route.name}-${width}.png`;
      await page.screenshot({ path: path.join(OUT, file), fullPage: true }).catch(() => {});
      results.push({ ...route, width, status, finalUrl: page.url().replace(BASE, ''), ...metrics, consoleErrors, failed, file });
      process.stdout.write(`${status} ${width} ${route.path}${metrics.overflowX ? ' OVERFLOW' : ''}${consoleErrors.length ? ' CONSOLE' : ''}${failed.length ? ' NET' : ''}\n`);
      await ctx.close();
    }
  }
  fs.writeFileSync(path.join(OUT, 'results.json'), JSON.stringify(results, null, 1));
  await browser.close();
})();
