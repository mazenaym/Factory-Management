// Shell behaviour: flat module sidebar (TASK-061), collapse, mobile bottom navigation, Ctrl+K palette, "+ جديد", toasts, logo.
const { test, expect } = require('@playwright/test');

test('sidebar lists every module flat and keeps the current one active', async ({ page }) => {
  await page.goto('/Treasury/Movements');
  await expect(page).toHaveURL(/\/treasury\/movements$/i);
  const nav = page.locator('.app-nav');
  for (const module of ['الإنتاج', 'المخزون', 'المبيعات', 'المشتريات', 'الخزينة', 'الحسابات', 'التقارير', 'الإعدادات'])
    await expect(nav.getByRole('link', { name: module, exact: true })).toBeVisible();
  await expect(nav.locator('button')).toHaveCount(0);
  await expect(nav.locator('a.is-active')).toHaveText(/الخزينة/);
  await expect(page.locator('nav.module-tabs a[aria-current=page]')).toHaveText('حركة الخزينة');
  await expect(page.locator('.app-breadcrumb')).toContainText('الخزينة');
});

test('every screen is two clicks away: module, then card', async ({ page }) => {
  await page.goto('/');
  await page.locator('.app-nav').getByRole('link', { name: 'المبيعات', exact: true }).click();
  await page.locator('.module-hub').locator('a.hub-card[href="/sales/customers"]').click();
  await expect(page).toHaveURL(/\/sales\/customers$/);
});

test('sidebar collapses to an icon rail and remembers it', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto('/');
  await page.locator('.app-collapse-btn').click();
  await expect(page.locator('html')).toHaveClass(/sidebar-collapsed/);
  await expect.poll(async () => (await page.locator('.app-sidebar').boundingBox()).width).toBeLessThan(90); // after the width transition
  await page.reload();
  await expect(page.locator('html')).toHaveClass(/sidebar-collapsed/);
  await page.locator('.app-collapse-btn').click();
  await expect(page.locator('html')).not.toHaveClass(/sidebar-collapsed/);
});

test('mobile: bottom navigation replaces the sidebar', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.goto('/');
  await expect(page.locator('.app-sidebar')).toBeHidden();
  await expect(page.locator('.app-bottom-nav')).toBeVisible();
  await page.locator('.app-bottom-nav [data-module="more"]').click();
  await expect(page.locator('#more-sheet')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.locator('#more-sheet')).toBeHidden();
});

test('Ctrl+K opens the palette and Enter opens a screen', async ({ page }) => {
  await page.goto('/');
  await page.keyboard.press('Control+k');
  const palette = page.locator('dialog.app-palette');
  await expect(palette).toBeVisible();
  await palette.locator('input').fill('موردين');
  await expect(palette.locator('[role=option][aria-selected=true]')).toContainText('الموردين');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/\/purchases\/suppliers$/);
});

test('palette searches records through the existing list filters', async ({ page }) => {
  await page.goto('/');
  await page.locator('[data-palette-open]').click();
  await page.locator('dialog.app-palette input').fill('تجريبي');
  await page.locator('[role=option]', { hasText: 'في العملاء' }).click();
  await expect(page).toHaveURL(/\/sales\/customers\?q=/);
  await expect(page.locator('main')).toContainText('عميل تجريبي');
});

test('"+ جديد" offers the main documents', async ({ page }) => {
  await page.goto('/Reports');
  await page.locator('.app-new-btn').click();
  const menu = page.locator('#quick-create');
  await expect(menu).toBeVisible();
  for (const label of ['فاتورة بيع', 'فاتورة شراء', 'سند قبض / صرف', 'أمر تشغيل']) await expect(menu.getByRole('menuitem', { name: label })).toBeVisible();
  await menu.getByRole('menuitem', { name: 'فاتورة شراء' }).click();
  await expect(page).toHaveURL(/\/purchases\/invoices\/Create/);
});

test('logo: vector mark in the sidebar, sharp transparent logo with srcset on login, favicon set', async ({ page, browser, baseURL }) => {
  await page.goto('/');
  await expect(page.locator('.app-brand-mark')).toHaveAttribute('src', /logo-mark-on-dark\.svg/);
  const anon = await browser.newContext({ baseURL });
  const login = await anon.newPage();
  await login.goto('/Account/Login');
  const logo = login.locator('.login-brand-logo');
  await expect(logo).toHaveAttribute('srcset', /@3x/);
  expect(await logo.evaluate(img => getComputedStyle(img).backgroundColor)).toBe('rgba(0, 0, 0, 0)');
  for (const href of ['/favicon.ico', '/images/brand/logo-mark.svg', '/images/brand/apple-touch-icon.png', '/site.webmanifest'])
    expect((await login.request.get(href)).status(), href).toBe(200);
  await anon.close();
});
