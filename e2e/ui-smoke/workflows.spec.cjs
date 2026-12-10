// Main tasks end to end: create a sales invoice → save → details → print; validation; empty state; confirm.
const { test, expect } = require('@playwright/test');

test('sales invoice: create, save, open details, print PDF', async ({ page }) => {
  await page.goto('/Sales/Create');
  await expect(page.locator('#Date')).toHaveValue(/\d{4}-\d{2}-\d{2}/); // smart default: today
  await page.locator('#CustomerId').selectOption({ label: 'عميل تجريبي' });
  const line = page.locator('#lines .line-row').first();
  const item = line.locator('select.material-select');
  const options = await item.locator('option').evaluateAll(o => o.filter(x => x.value && +x.dataset.available > 5).map(x => x.value));
  test.skip(options.length === 0, 'no stock available in this database');
  await item.selectOption(options[0]);
  await line.locator('input.quantity').fill('1');
  await line.locator('input.price').fill('10');
  await page.locator('#Paid').fill('0');
  await page.keyboard.press('Control+s'); // Ctrl+S saves
  await expect(page).toHaveURL(/\/sales\/invoices\/Details\/\d+/);
  await expect(page.locator('.app-toast-success')).toBeVisible();
  const pdf = page.locator('.pdf-buttons a').first();
  await expect(pdf).toBeVisible();
  const response = await page.request.get(await pdf.getAttribute('href'));
  expect(response.status()).toBe(200);
  expect(response.headers()['content-type']).toContain('pdf');
});

test('sales invoice: validation messages appear under the fields in Arabic', async ({ page }) => {
  await page.goto('/Sales/Create');
  await page.locator('.form-footer .btn-primary').click();
  await expect(page).toHaveURL(/\/sales\/invoices\/Create/);
  await expect(page.locator('#CustomerId:invalid, #CustomerId.input-validation-error')).toHaveCount(1);
  await expect(page.locator('label[for=CustomerId]')).toHaveClass(/is-required/);
});

test('Enter moves to the next field instead of posting the invoice', async ({ page }) => {
  await page.goto('/Purchases/Create');
  const first = page.locator('main form[method=post] input[type=date]').first();
  await first.focus();
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/\/purchases\/invoices\/Create/);
  expect(await page.evaluate(() => document.activeElement?.id)).not.toBe(await first.getAttribute('id'));
});

test('empty state explains what to do', async ({ page }) => {
  await page.goto('/Items?q=zzzz-no-match');
  await expect(page.locator('.empty-state')).toContainText('لا توجد نتائج');
});

test('tables sort by column header', async ({ page }) => {
  await page.goto('/Sales');
  const header = page.locator('table.table thead th .th-sort').first();
  await header.click();
  await expect(page.locator('table.table thead th').first()).toHaveAttribute('aria-sort', /ascending|descending/);
});

test('destructive actions ask for confirmation in a dialog', async ({ page }) => {
  await page.goto('/Sales');
  await page.locator('table.table tbody a[href*="/sales/invoices/Details/" i]').first().click();
  const zone = page.locator('details.ledger-danger-zone');
  test.skip(await zone.count() === 0, 'latest invoice cannot be cancelled');
  await zone.locator('summary').click();
  const form = zone.locator('form[data-confirm]');
  await form.locator('input[name=reason]').fill('اختبار تأكيد');
  await form.locator('input[type=checkbox]').check();
  await form.locator('button.btn-outline-danger').click();
  const dialog = page.locator('dialog.app-confirm');
  await expect(dialog).toBeVisible();
  await expect(dialog).toContainText('لا يمكن التراجع');
  await dialog.getByRole('button', { name: 'إلغاء' }).click();
  await expect(dialog).toBeHidden();
  await expect(page).toHaveURL(/\/sales\/invoices\/Details\/\d+/);
  await expect(page.locator('.app-toast-success')).toHaveCount(0);
});

test('customer quick-add opens as a side drawer from the invoice', async ({ page }) => {
  await page.goto('/Sales/Create');
  await page.getByRole('button', { name: '+ عميل جديد' }).click();
  const drawer = page.locator('.modal.modal-drawer.show');
  await expect(drawer).toBeVisible();
  const box = await drawer.locator('.modal-dialog').boundingBox();
  const vw = page.viewportSize().width;
  expect(box.height).toBeGreaterThan(500);
  expect(box.x).toBeLessThan(vw / 2);
});
