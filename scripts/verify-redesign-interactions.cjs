// Read-only browser interaction fixtures; POST responses are mocked or aborted.
const assert=require('node:assert/strict');const fs=require('node:fs');const path=require('node:path');
const {chromium}=require('playwright');
const base=process.env.LEDGER_PREVIEW_BASE||'http://127.0.0.1:5088';
const out=path.resolve('docs/ui-ux-implementation/previews/full-redesign');
(async()=>{
 const browser=await chromium.launch({headless:true,executablePath:process.env.LEDGER_BROWSER_PATH||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
 const page=await browser.newPage();const results=[];const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.route('**/*',route=>route.request().method()==='POST'?route.abort():route.continue());
 const go=async(screen,width=360,query='',role='Owner')=>{await page.setViewportSize({width,height:900});await page.goto(`${base}/preview/${role}?screen=${screen}${query}`);await page.evaluate(()=>document.fonts.ready);};
 const number=async(locator,value)=>{await locator.focus();await locator.fill(value);};
 const formdata=async(selector)=>page.locator(selector).evaluate(f=>Object.fromEntries(new FormData(f)));
 try{
  for(const role of ['Owner','Admin','Employee'])for(const width of [1366,360,768,1024]){
   await go(role==='Employee'?'Inventory/Index':'More/Index',width,'',role);
   assert.equal(await page.locator('.top-actions form').getAttribute('action'),'/Account/Logout');
   assert.equal(await page.locator('.top-actions form').getAttribute('method'),'post');
   const nav=await page.locator('.factory-nav a').evaluateAll(a=>a.map(x=>x.getAttribute('href')));
   if(role==='Employee')assert.deepEqual(nav,['/Inventory']);else assert.equal(nav.length,7);
   if(width<1024){
    const toggle=page.locator('.nav-toggle');await toggle.click();assert.equal(await toggle.getAttribute('aria-expanded'),'true');assert.equal(await page.locator('.factory-main').evaluate(x=>x.inert),true);
    assert.equal(await page.locator('.drawer-close').evaluate(x=>x===document.activeElement),true);
    await page.locator('.factory-brand').focus();await page.keyboard.press('Shift+Tab');assert.equal(await page.locator('#main-nav a').last().evaluate(x=>x===document.activeElement),true);
    await page.keyboard.press('Tab');assert.equal(await page.locator('.factory-brand').evaluate(x=>x===document.activeElement),true);
    await page.keyboard.press('Escape');assert.equal(await toggle.evaluate(x=>x===document.activeElement),true);
    await toggle.click();await page.locator('.drawer-close').click();assert.equal(await toggle.getAttribute('aria-expanded'),'false');
    await toggle.click();await page.locator('.drawer-overlay').click({position:{x:2,y:500}});assert.equal(await toggle.getAttribute('aria-expanded'),'false');
   }
   results.push(`drawer/roles/logout ${role}/${width}`);
  }
  await go('More/Index',1366);assert.deepEqual(await page.locator('.ledger-directory>a').evaluateAll(a=>a.map(x=>x.getAttribute('href'))),['/Items','/ProductionStages','/ExpenseCategories','/Reports','/Inventory']);results.push('More: all five destinations');
  await go('Inventory/Details',360,'','Employee');assert.equal(await page.locator('body').innerText().then(t=>t.includes('التكلفة الأصلية:')),false);assert.equal(await page.locator('a[href^="/Operations?batchId"]').count(),0);results.push('Employee batch cost/action exclusions');
  for(const module of ['Purchases','Sales']){
   await go(`${module}/Create`);
   await number(page.locator('.quantity').first(),'10.125');await number(page.locator('.price').first(),'12.3456');await page.locator('h1').click();
   const data=await formdata('#workflow');assert.equal(data['Lines[0].Quantity'],'10.125');assert.equal(data['Lines[0].UnitPrice'],'12.3456');assert.ok(data.RequestKey);assert.ok(data.__RequestVerificationToken);
   await page.locator('#add-line').click();assert.equal(await page.locator('#lines > .line-row').count(),2);
   await page.locator('#lines > .line-row').first().locator('.remove-row').first().click();assert.equal(await page.locator('#lines > .line-row').count(),1);assert.equal(await page.locator('.quantity').first().getAttribute('name'),'Lines[0].Quantity');
   if(module==='Sales'){
    await page.locator('.allocations summary').click();await page.locator('.add-allocation').click();await number(page.locator('.allocation-row input[type=number]'),'1.125');await page.locator('h1').click();
    assert.equal((await formdata('#workflow'))['Lines[0].Allocations[0].Quantity'],'1.125');
   }
   const party=module==='Purchases'?'SupplierId':'CustomerId';
   await page.locator('[data-bs-target="#new-party"]').click();await page.waitForFunction(()=>document.querySelector('#new-party').classList.contains('show'));assert.equal(await page.locator('#new-party').isVisible(),true);
   // Mock the existing JSON contract, without executing CreateInline.
   await page.route(`**/${module==='Purchases'?'Suppliers':'Customers'}/CreateInline`,route=>route.fulfill({status:200,contentType:'application/json',body:JSON.stringify({id:9,name:'طرف جديد في المعاينة'})}));
   await page.locator('#new-party-name').fill('طرف جديد');await page.locator('[data-inline-party] .modal-footer .btn-primary').click();
   await page.waitForFunction(id=>document.getElementById(id).value==='9',party);assert.equal(await page.locator('#lines > .line-row').count(),1);await page.waitForFunction(id=>document.getElementById(id)===document.activeElement,party);assert.equal(await page.locator(`#${party}`).evaluate(x=>x===document.activeElement),true);
   results.push(`${module}: raw decimals, add/remove/indexing, nested allocation if sale, inline JSON selection/focus`);
  }
  for(const module of ['Sorting','Production']){
   await go(`${module}/Create`);await number(page.locator('#inputs .input-quantity').first(),'10.125');await number(page.locator('#lines .quantity').first(),'10.125');await page.locator('h1').click();
   const data=await formdata('#workflow');assert.equal(data['Inputs[0].Quantity'],'10.125');assert.equal(data['Lines[0].Quantity'],'10.125');
   const add=page.locator('#add-input');await add.evaluate(el=>el.closest('details').open=true);await add.click();assert.equal(await page.locator('#inputs > .input-row').count(),2);
   await page.locator('#add-line').click();await page.locator('#add-waste').click();assert.equal(await page.locator('#waste-lines > .line-row').count(),1);
   const names=await page.locator('#workflow #lines select[name],#workflow #waste-lines select[name]').evaluateAll(a=>a.map(x=>x.name));assert.deepEqual(names,['Lines[0].ItemId','Lines[1].ItemId','Lines[2].ItemId']);
   results.push(`${module}: multi-input/output/waste ownership and decimal FormData`);
  }
  await go('Attendance/Day');await page.locator('#all-present').click();assert.equal(await page.locator('input[value=Present]').first().isChecked(),true);await number(page.locator('input[name="Rows[0].OvertimeHours"]'),'1.125');await page.locator('h1').click();assert.equal((await formdata('.ledger-page form[method=post]'))['Rows[0].OvertimeHours'],'1.125');results.push('Daily attendance: all-present and precise overtime; atomic POST remains one form');
  await go('Associations/Index');await page.locator('[data-association-payment]').first().click();await page.locator('#association-payment').waitFor({state:'visible'});await page.waitForFunction(()=>document.querySelector('#association-payment-amount')===document.activeElement);assert.equal(await page.locator('#association-payment').isVisible(),true);assert.ok((await formdata('#association-payment-form')).requestKey);assert.equal(await page.locator('#association-payment-amount').getAttribute('max'),await page.locator('[data-association-payment]').first().getAttribute('data-remaining'));await page.keyboard.press('Escape');await page.locator('#association-payment').waitFor({state:'hidden'});assert.equal(await page.locator('#association-payment').isVisible(),false);results.push('Association payment: modal, remaining/max, replay key and Escape');
  await go('Account/Login',360,'','Anonymous');await page.locator('#Password').fill('fixture-password');await page.locator('.login-password-toggle').click();assert.equal(await page.locator('#Password').getAttribute('type'),'text');assert.equal(await page.locator('.login-password-toggle').getAttribute('aria-pressed'),'true');results.push('Anonymous login: password reveal; credential POST not executed');
  await go('Purchases/Create',360,'&state=invalid');assert.equal(await page.locator('.validation-summary-errors').evaluate(x=>x===document.activeElement),true);results.push('Server validation fixture: focusable error summary');
  await go('Reports/Index',1366,'&type=Expense');const fields=await formdata('.ledger-general-filters');for(const name of ['from','to','itemId','partyId','workerId','categoryId','status','q','type'])assert.ok(Object.hasOwn(fields,name));assert.equal(await page.locator('.ledger-filter-secondary select[name=itemId]').count(),1);await page.locator('.ledger-general-filters [name=type]').selectOption('Sale');assert.equal(await page.locator('.ledger-general-filters > .row select[name=itemId]').count(),1);assert.equal(await page.locator('.ledger-filter-secondary select[name=categoryId]').count(),1);results.push('Report filters: ignored controls serialized; type changes regroup fields without changing results');
  await go('Reports/Profitability',1366,'&section=Source');await page.emulateMedia({media:'print'});await page.evaluate(()=>window.dispatchEvent(new Event('beforeprint')));assert.equal(await page.locator('.factory-sidebar').isVisible(),false);assert.equal(await page.locator('thead').evaluate(el=>getComputedStyle(el).display),'table-header-group');await page.pdf({path:path.join(out,'profitability-current-page.pdf'),format:'A4',landscape:true,printBackground:true});await page.evaluate(()=>window.dispatchEvent(new Event('afterprint')));await page.emulateMedia({media:'screen'});results.push('Current-page print: hidden shell, real table headers, PDF generated');
  await go('Purchases/Details',360);const closed=await page.locator('.ledger-page details:not([open])').count();assert.ok(closed>0);await page.evaluate(()=>{window.dispatchEvent(new Event('beforeprint'));window.dispatchEvent(new Event('beforeprint'));});assert.equal(await page.locator('.ledger-page details:not([open])').count(),0);await page.evaluate(()=>window.dispatchEvent(new Event('afterprint')));assert.equal(await page.locator('.ledger-page details:not([open])').count(),closed);results.push('Print disclosures: expand all evidence and restore original state, including repeated events');
  await go('Purchases/Create',360);await page.locator('#workflow').evaluate(f=>f.addEventListener('submit',e=>e.preventDefault()));await page.locator('#workflow .form-footer button').click();assert.equal(await page.locator('#SupplierId').evaluate(x=>x===document.activeElement),true);assert.ok(await page.locator('.field-validation-error').count()>0);results.push('Native invalid invoice: Arabic field feedback and first-invalid focus without POST');
  await go('Inventory/Opening',360);await number(page.locator('[name=Quantity]'),'12.125');await number(page.locator('[name=HistoricalCost]'),'2500.99');await page.locator('h1').click();const opening=await formdata('form.ledger-entry-form');assert.equal(opening.Quantity,'12.125');assert.equal(opening.HistoricalCost,'2500.99');assert.ok(opening.RequestKey);results.push('Opening stock: separate raw KG and historical total cost');
  assert.deepEqual(errors,[]);
 }finally{fs.writeFileSync(path.join(out,'interaction-checks.json'),JSON.stringify({passed:results,errors},null,2));await browser.close();}
 console.log(`PASS: ${results.length} interaction groups; no transaction POST or DB operation`);
})();
