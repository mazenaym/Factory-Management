// Read-only browser checks against a standalone Razor fixture host (no app login/DB).
// Requires Playwright on NODE_PATH and LEDGER_PREVIEW_BASE pointing at that host.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');
const base = process.env.LEDGER_PREVIEW_BASE || 'http://127.0.0.1:5087';
const output = path.resolve('docs/ui-ux-implementation/previews/task-01');
const expected = ['/Items', '/ProductionStages', '/ExpenseCategories', '/Reports', '/Inventory'];
(async () => {
    fs.mkdirSync(output, { recursive: true });
    const browser = await chromium.launch({ headless: true, ...(process.env.LEDGER_BROWSER_PATH ? { executablePath: process.env.LEDGER_BROWSER_PATH } : {}) });
    const checks = [];
    try {
        const page = await browser.newPage();
        const errors = [];
        page.on('pageerror', error => errors.push(error.message));
        for (const role of ['Owner', 'Admin', 'Employee']) {
            for (const width of [1366, 360, 768, 1024]) {
                await page.setViewportSize({ width, height: 900 });
                await page.goto(`${base}/preview/${role}`);
                await page.evaluate(() => document.fonts.ready);
                assert.equal(await page.locator('html').getAttribute('dir'), 'rtl');
                assert.equal(await page.locator('html').getAttribute('lang'), 'ar');
                assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, `${role}/${width}: overflow`);
                const nav = await page.locator('.factory-nav a').evaluateAll(items => items.map(x => x.getAttribute('href')));
                if (role === 'Employee') assert.deepEqual(nav, ['/Inventory']);
                else {
                    assert.deepEqual(await page.locator('.ledger-directory>a').evaluateAll(items => items.map(x => x.getAttribute('href'))), expected);
                    assert.equal(nav.length, 7);
                    assert.equal(await page.locator('.sidebar-bottom>a').getAttribute('href'), '/More');
                }
                assert.equal(await page.locator('.top-actions form').getAttribute('method'), 'post');
                assert.equal(await page.locator('.top-actions form').getAttribute('action'), '/Account/Logout');
                assert.equal(await page.locator('.top-actions input[name="__RequestVerificationToken"]').count(), 1);
                assert.equal(await page.locator('.nav-toggle').isVisible(), width < 1024);
                if (width < 1024) {
                    assert.equal(await page.locator('#main-nav').evaluate(x => x.inert), true);
                    await page.locator('.nav-toggle').click();
                    assert.equal(await page.locator('.nav-toggle').getAttribute('aria-expanded'), 'true');
                    assert.equal(await page.locator('.factory-main').evaluate(x => x.inert), true);
                    assert.equal(await page.locator('.drawer-close').evaluate(x => x === document.activeElement), true);
                    // Shift+Tab wraps from first drawer control to the last; Tab wraps back.
                    await page.locator('.factory-brand').focus();
                    await page.keyboard.press('Shift+Tab');
                    assert.equal(await page.locator('#main-nav a').last().evaluate(x => x === document.activeElement), true);
                    await page.keyboard.press('Tab');
                    assert.equal(await page.locator('.factory-brand').evaluate(x => x === document.activeElement), true);
                    await page.keyboard.press('Escape');
                    assert.equal(await page.locator('.nav-toggle').getAttribute('aria-expanded'), 'false');
                    assert.equal(await page.locator('.nav-toggle').evaluate(x => x === document.activeElement), true);
                    assert.equal(await page.locator('.factory-main').evaluate(x => x.inert), false);
                    await page.locator('.nav-toggle').click();
                    await page.locator('.drawer-close').click();
                    assert.equal(await page.locator('.nav-toggle').evaluate(x => x === document.activeElement), true);
                    await page.locator('.nav-toggle').click();
                    await page.locator('.drawer-overlay').click({ position: { x: 5, y: 850 } });
                    assert.equal(await page.locator('.nav-toggle').evaluate(x => x === document.activeElement), true);
                }
                if (role === 'Owner' && [1366, 360].includes(width)) {
                    await page.screenshot({ path: path.join(output, `more-owner-${width}.png`), fullPage: true });
                    if (width === 360) {
                        await page.locator('.nav-toggle').click();
                        await page.waitForFunction(() => document.querySelector('#main-nav').getBoundingClientRect().right <= innerWidth + 1);
                        await page.screenshot({ path: path.join(output, 'more-owner-360-drawer.png'), fullPage: false });
                        await page.keyboard.press('Escape');
                    }
                }
                checks.push(`${role}/${width}: RTL, overflow, role nav, logout form/token, drawer/focus`);
            }
        }
        // Breakpoint transitions remove stale open/inert state.
        await page.setViewportSize({ width: 360, height: 900 });
        await page.goto(`${base}/preview/Owner`);
        await page.locator('.nav-toggle').click();
        await page.setViewportSize({ width: 1366, height: 900 });
        await page.waitForFunction(() => !document.body.classList.contains('drawer-open'));
        assert.equal(await page.locator('.factory-main').evaluate(x => x.inert), false);
        assert.equal(await page.locator('#main-nav').evaluate(x => x.inert), false);
        await page.setViewportSize({ width: 360, height: 900 });
        await page.waitForFunction(() => document.querySelector('#main-nav').inert);
        // Skip link is reachable as the first keyboard target.
        await page.goto(`${base}/preview/Owner`);
        await page.keyboard.press('Tab');
        assert.equal(await page.locator('.skip-link').evaluate(x => x === document.activeElement), true);
        await page.keyboard.press('Enter');
        assert.equal(await page.locator('#main-content').evaluate(x => x === document.activeElement), true);
        const smoke = [];
        for (const screen of ['Dashboard', 'Inventory', 'Purchase', 'Production', 'Attendance', 'Reports']) {
            for (const width of [1366, 360]) {
                await page.setViewportSize({ width, height: 900 });
                const response = await page.goto(`${base}/preview/Owner?screen=${screen}`);
                assert.equal(response.status(), 200, screen);
                assert.equal(await page.locator('#main-content h1').count(), 1, screen);
                assert.equal(await page.locator('.ledger-pilot').count(), 0);
                // Business controls retain their pre-adapter visual styling; only chrome/space changes.
                const styles = () => [...document.querySelectorAll('#main-content .btn-primary,#main-content .form-control,#main-content .table')].map(x => {
                    const s = getComputedStyle(x); return [s.color,s.backgroundColor,s.borderRadius,s.fontFamily,s.fontSize];
                });
                const after = await page.evaluate(styles);
                await page.locator('link[href*="ledger.css"]').evaluate(x => x.disabled = true);
                assert.deepEqual(await page.evaluate(styles), after, `${screen}/${width}: business CSS changed`);
                smoke.push(`${screen}/${width}: actual compiled view, empty fixture, business styles unchanged`);
            }
        }
        await page.goto(`${base}/preview/Anonymous?screen=Login`);
        assert.equal(await page.locator('form[method="post"] input[name="Email"]').count(), 1);
        assert.equal(await page.locator('form[method="post"] input[name="Password"]').count(), 1);
        assert.equal(await page.locator('form[method="post"] input[name="__RequestVerificationToken"]').count(), 1);
        assert.equal(await page.locator('#main-nav').count(), 0);
        assert.deepEqual(errors, []);
        fs.writeFileSync(path.join(output, 'browser-checks.json'), JSON.stringify({ host: 'isolated Razor fixture, no database services; not authenticated application', checks, smoke, errors, extra: ['breakpoint reset', 'skip-link keyboard', 'anonymous compiled login form'], unverified: ['real login/logout', 'controller authorization integration', 'populated business pages', '200% zoom'] }, null, 2));
        console.log(`PASS: ${checks.length} role/viewport cases, ${smoke.length} business-view smoke cases, anonymous login form, breakpoint reset, skip-link, no JS errors. Screenshots: ${output}`);
    } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
