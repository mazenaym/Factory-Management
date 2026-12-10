// TASK-061: page-per-module navigation. For every module and at 375 / 768 / 1440 px:
// open it from the sidebar (desktop) or the bottom navigation / "المزيد" sheet (mobile, tablet), check the hub lists every
// screen, open every card and check the tabs with the right one active, walk every tab, return to "نظرة عامة".
// Screenshots go to docs/ui-audit/nav/. Run: cd e2e && npx playwright test navigation
const { test, expect } = require('@playwright/test');
const path = require('node:path');
const fs = require('node:fs');
const modules = require('./modules.cjs');

const SHOTS = path.resolve(__dirname, '../../docs/ui-audit/nav');
fs.mkdirSync(SHOTS, { recursive: true });
const BOTTOM = ['sales', 'treasury', 'inventory'];
const viewports = [
  { name: 'mobile', width: 375, height: 812 },
  { name: 'tablet', width: 768, height: 1024 },
  { name: 'desktop', width: 1440, height: 900 },
];

const pathOf = page => { const u = new URL(page.url()); return u.pathname + u.search; };
async function expectNoHorizontalOverflow(page, where) {
  const { scroll, client } = await page.evaluate(() => ({ scroll: document.documentElement.scrollWidth, client: document.documentElement.clientWidth }));
  expect(scroll, `horizontal overflow on ${where}`).toBeLessThanOrEqual(client);
}
async function shot(page, name) { await page.screenshot({ path: path.join(SHOTS, `${name}.png`), fullPage: false }); }

async function openModule(page, vp, mod) {
  await page.goto('/');
  if (vp.width >= 1024) {
    await expect(page.locator('.app-bottom-nav')).toBeHidden();
    const link = page.locator('.app-sidebar .app-nav').getByRole('link', { name: mod.label, exact: true });
    await expect(link.locator('.app-nav-caret')).toHaveCount(0); // flat: no accordion arrows
    await link.click();
  } else {
    await expect(page.locator('.app-sidebar')).toBeHidden();
    const bottom = page.locator('.app-bottom-nav');
    await expect(bottom).toBeVisible();
    if (BOTTOM.includes(mod.key)) await bottom.locator(`a[data-module="${mod.key}"]`).click();
    else {
      await bottom.locator('[data-module="more"]').click();
      const sheet = page.locator('#more-sheet');
      await expect(sheet).toBeVisible();
      await sheet.getByRole('link', { name: mod.label, exact: true }).click();
    }
  }
  await expect(page).toHaveURL(new RegExp(`/${mod.key}$`));
}

for (const vp of viewports) {
  test.describe(`${vp.name} ${vp.width}px`, () => {
    test.use({ viewport: { width: vp.width, height: vp.height } });

    for (const mod of modules) {
      test(`${mod.key}: hub → every card → every tab → overview`, async ({ page }) => {
        test.setTimeout(180_000);
        await openModule(page, vp, mod);

        // Hub: header + every screen as a clickable card, in config order; module marked active in the navigation.
        const hub = page.locator('.module-hub');
        await expect(hub.locator('h1')).toHaveText(mod.label);
        const cards = hub.locator('a.hub-card');
        expect(await cards.evaluateAll(a => a.map(x => x.getAttribute('href')))).toEqual(mod.screens);
        if (vp.width >= 1024) await expect(page.locator(`.app-sidebar a[data-module="${mod.key}"]`)).toHaveClass(/is-active/);
        await expect(page.locator('.module-tabs')).toHaveCount(0);
        await expectNoHorizontalOverflow(page, `${mod.route ?? mod.key} hub`);
        await shot(page, `${vp.name}-${mod.key}-hub`);

        // Each card opens its screen with the tab strip and the matching tab active.
        for (const [i, screen] of mod.screens.entries()) {
          if (i > 0) await page.goto(`/${mod.key}`);
          await page.locator(`a.hub-card[href="${screen}"]`).click();
          await expect(page).toHaveURL(u => u.pathname.toLowerCase() === screen.toLowerCase());
          const tabs = page.locator('nav.module-tabs');
          await expect(tabs).toBeVisible();
          await expect(tabs.locator('a').first()).toHaveText('نظرة عامة');
          await expect(tabs.locator('a[aria-current=page]')).toHaveAttribute('href', screen);
          await expect(tabs.locator('a[aria-current=page]')).toBeInViewport();
          await expect(page.locator('.app-breadcrumb')).toContainText(mod.label);
          if (vp.width >= 1024) await expect(page.locator(`.app-sidebar a[data-module="${mod.key}"]`)).toHaveClass(/is-active/);
          else await expect(page.locator('.app-back-btn')).toHaveAttribute('href', `/${mod.key}`);
          await expectNoHorizontalOverflow(page, screen);
          if (i === 0) await shot(page, `${vp.name}-${mod.key}-screen`);
        }

        // Walk every tab from the last screen, then back to the hub through "نظرة عامة".
        for (const screen of mod.screens) {
          await page.locator(`nav.module-tabs a[href="${screen}"]`).click();
          await expect(page).toHaveURL(u => u.pathname.toLowerCase() === screen.toLowerCase());
          await expect(page.locator('nav.module-tabs a[aria-current=page]')).toHaveAttribute('href', screen);
        }
        await page.locator('nav.module-tabs a').first().click();
        await expect(page).toHaveURL(new RegExp(`/${mod.key}$`));
      });
    }

    test('dashboard lists every module and the daily actions are unchanged', async ({ page }) => {
      await page.goto('/');
      await expect(page.locator('.ledger-action-dock')).toContainText('تعمل إيه دلوقتي؟');
      const cards = page.locator('.home-modules a.hub-card');
      expect(await cards.evaluateAll(a => a.map(x => x.getAttribute('href')))).toEqual(modules.map(m => `/${m.key}`));
      await expectNoHorizontalOverflow(page, 'dashboard');
      await shot(page, `${vp.name}-dashboard`);
    });

    if (vp.width < 1024) {
      test('bottom navigation, "المزيد" sheet and the "+ جديد" button', async ({ page }) => {
        await page.goto('/sales/invoices');
        const bottom = page.locator('.app-bottom-nav');
        for (const key of ['home', 'sales', 'treasury', 'inventory', 'more']) {
          const item = bottom.locator(`[data-module="${key}"]`);
          await expect(item).toBeVisible();
          expect((await item.boundingBox()).height).toBeGreaterThanOrEqual(44);
        }
        await expect(bottom.locator('[data-module="sales"]')).toHaveAttribute('aria-current', 'page');

        await bottom.locator('[data-module="more"]').click();
        const more = page.locator('#more-sheet');
        await expect(more).toBeVisible();
        await expect(more.locator('a.app-sheet-tile')).toHaveCount(modules.length - BOTTOM.length);
        await shot(page, `${vp.name}-more-sheet`);
        await page.keyboard.press('Escape');
        await expect(more).toBeHidden();

        const fab = page.locator('.app-fab');
        await expect(fab).toBeVisible();
        await expect(page.locator('.app-new-btn')).toBeHidden();
        await fab.click();
        const create = page.locator('#create-sheet');
        await expect(create).toBeVisible();
        await shot(page, `${vp.name}-create-sheet`);
        await create.getByRole('link', { name: 'فاتورة شراء' }).click();
        await expect(page).toHaveURL(/\/purchases\/invoices\/Create$/);

        // A module outside the bottom bar: "المزيد" shows its name while inside it.
        await page.goto('/reports/profitability');
        await expect(bottom.locator('[data-module="more"]')).toHaveClass(/is-active/);
        await expect(bottom.locator('[data-module="more"]')).toContainText('التقارير');
        await page.locator('.app-back-btn').click();
        await expect(page).toHaveURL(/\/reports$/);
      });

      test('tab strip scrolls sideways and keeps the active tab visible', async ({ page }) => {
        await page.goto('/treasury/reconciliations');
        const tabs = page.locator('nav.module-tabs');
        const { overflow, position } = await tabs.evaluate(el => ({ overflow: getComputedStyle(el).overflowX, position: getComputedStyle(el).position }));
        expect(overflow).toBe('auto');
        expect(position).toBe('sticky');
        await expect(tabs.locator('a[aria-current=page]')).toBeInViewport();
        await page.mouse.wheel(0, 600);
        await expect(tabs).toBeInViewport(); // sticky under the topbar
      });
    }
  });
}

test.describe('legacy URLs', () => {
  for (const [from, to] of modules.redirects) {
    test(`${from} → ${to}`, async ({ request }) => {
      const res = await request.get(from, { maxRedirects: 0 });
      expect(res.status(), from).toBe(from.includes('?') && /^\/(Sales|Inventory|Accounts|Reports)\?/.test(from) ? 302 : 301);
      expect(res.headers().location).toBe(to);
    });
  }

  test('redirect lands on a working page', async ({ page }) => {
    await page.goto('/Sales/Details/5');
    await expect(page).toHaveURL(/\/sales\/invoices\/Details\/5$/);
    await expect(page.locator('nav.module-tabs a[aria-current=page]')).toHaveAttribute('href', '/sales/invoices');
    await expect(page.locator('.app-breadcrumb li')).toHaveCount(4);
  });

  for (const url of modules.unchanged) {
    test(`${url} already is the new address`, async ({ request }) => {
      expect((await request.get(url, { maxRedirects: 0 })).status(), url).toBe(200);
    });
  }

  test('old module index without filters opens the hub', async ({ page }) => {
    for (const url of modules.hubs) {
      await page.goto(url);
      await expect(page).toHaveURL(new RegExp(`${url}$`, 'i'));
      await expect(page.locator('.module-hub h1')).toHaveText(modules.find(m => `/${m.key}` === url.toLowerCase()).label);
    }
  });
});

test('palette and "+ جديد" use the new URLs', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto('/');
  await page.keyboard.press('Control+k');
  const palette = page.locator('dialog.app-palette');
  await palette.locator('input').fill('مبيعات');
  await expect(palette.locator('[role=option]').first()).toContainText('المبيعات');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/\/sales$/);
  await page.locator('.app-new-btn').click();
  await page.locator('#quick-create').getByRole('menuitem', { name: 'فاتورة بيع' }).click();
  await expect(page).toHaveURL(/\/sales\/invoices\/Create$/);
});
