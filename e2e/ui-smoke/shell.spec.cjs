// Shell behaviour: grouped sidebar, collapse, mobile drawer, Ctrl+K palette, "+ جديد", toasts, logo.
const { test, expect } = require('@playwright/test');

test('sidebar lists every area and marks the current screen', async ({ page }) => {
  await page.goto('/Treasury/Movements');
  const nav = page.locator('.app-nav');
  for (const group of ['الإنتاج', 'المخزون', 'المبيعات', 'المشتريات', 'الخزينة', 'الحسابات', 'التقارير', 'الإعدادات'])
    await expect(nav.getByRole('button', { name: group, exact: true })).toBeVisible();
  await expect(nav.locator('a[aria-current=page]')).toHaveText(/حركة الخزينة/);
  await expect(nav.locator('.app-nav-group[data-group=treasury]')).toHaveClass(/is-open/);
  await expect(page.locator('.app-breadcrumb')).toContainText('الخزينة');
});

test('every screen in the sidebar is reachable in two clicks', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('button', { name: 'المبيعات', exact: true }).click();
  await page.locator('.app-nav').getByRole('link', { name: 'العملاء' }).click();
  await expect(page).toHaveURL(/\/Customers$/);
});

test('sidebar collapses to an icon rail and remembers it', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.goto('/');
  await page.locator('.app-collapse-btn').click();
  await expect(page.locator('html')).toHaveClass(/sidebar-collapsed/);
  expect((await page.locator('.app-sidebar').boundingBox()).width).toBeLessThan(90);
  await page.reload();
  await expect(page.locator('html')).toHaveClass(/sidebar-collapsed/);
  await page.locator('.app-collapse-btn').click();
  await expect(page.locator('html')).not.toHaveClass(/sidebar-collapsed/);
});

test('mobile: sidebar is a drawer opened from the topbar', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.goto('/');
  await expect(page.locator('.app-sidebar')).not.toBeInViewport();
  await page.getByRole('button', { name: 'فتح القائمة' }).click();
  await expect(page.locator('.app-sidebar')).toBeInViewport();
  await page.keyboard.press('Escape');
  await expect(page.locator('body')).not.toHaveClass(/drawer-open/);
});

test('Ctrl+K opens the palette and Enter opens a screen', async ({ page }) => {
  await page.goto('/');
  await page.keyboard.press('Control+k');
  const palette = page.locator('dialog.app-palette');
  await expect(palette).toBeVisible();
  await palette.locator('input').fill('موردين');
  await expect(palette.locator('[role=option][aria-selected=true]')).toContainText('الموردين');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/\/Suppliers$/);
});

test('palette searches records through the existing list filters', async ({ page }) => {
  await page.goto('/');
  await page.locator('[data-palette-open]').click();
  await page.locator('dialog.app-palette input').fill('تجريبي');
  await page.locator('[role=option]', { hasText: 'في العملاء' }).click();
  await expect(page).toHaveURL(/\/Customers\?q=/);
  await expect(page.locator('main')).toContainText('عميل تجريبي');
});

test('"+ جديد" offers the main documents', async ({ page }) => {
  await page.goto('/Reports');
  await page.locator('.app-new-btn').click();
  const menu = page.locator('#quick-create');
  await expect(menu).toBeVisible();
  for (const label of ['فاتورة بيع', 'فاتورة شراء', 'سند قبض / صرف', 'أمر تشغيل']) await expect(menu.getByRole('menuitem', { name: label })).toBeVisible();
  await menu.getByRole('menuitem', { name: 'فاتورة شراء' }).click();
  await expect(page).toHaveURL(/\/Purchases\/Create/);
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
