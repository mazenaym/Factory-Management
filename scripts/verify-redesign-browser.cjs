// Compiled Razor fixture verification. It never navigates to business controllers or submits POSTs.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { chromium } = require('playwright');
const base = process.env.LEDGER_PREVIEW_BASE || 'http://127.0.0.1:5088';
const out = path.resolve('docs/ui-ux-implementation/previews/full-redesign');
const screens = fs.readdirSync('Views', { withFileTypes: true }).filter(d => d.isDirectory()).flatMap(d => fs.readdirSync(`Views/${d.name}`).filter(f => f.endsWith('.cshtml') && !f.startsWith('_') && f !== 'Privacy.cshtml').map(f => `${d.name}/${f.slice(0,-7)}`));
(async () => {
 fs.mkdirSync(out,{recursive:true});
 const browser = await chromium.launch({headless:true,executablePath:process.env.LEDGER_BROWSER_PATH || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
 const page = await browser.newPage();
 const cases=[];let errors=[];page.on('pageerror',e=>errors.push(e.message));
 const run = async (screen,width,query='',role='Owner',shot=true) => {
  errors=[];await page.setViewportSize({width,height:900});
  const response=await page.goto(`${base}/preview/${role}?screen=${screen}${query}`,{waitUntil:'domcontentloaded',timeout:10000});
  const result={screen,width,query,role,status:response.status()};
  if(response.ok()) {
   await page.evaluate(()=>document.fonts.ready);
   Object.assign(result,await page.evaluate(()=>({rtl:document.documentElement.dir==='rtl',overflow:document.documentElement.scrollWidth>innerWidth,headings:document.querySelectorAll('h1').length,forms:document.forms.length,postTokens:[...document.forms].filter(f=>f.method==='post').every(f=>f.querySelector('[name=__RequestVerificationToken]')),tablesLabelled:[...document.querySelectorAll('.ledger-page tbody td:not([colspan])')].every(td=>td.dataset.label),duplicateIds:[...document.querySelectorAll('[id]:not(input[type=hidden][name=__Invariant])')].map(x=>x.id).filter((id,i,all)=>all.indexOf(id)!==i),wide:[...document.querySelectorAll('main *')].filter(el=>el.getBoundingClientRect().right>innerWidth+1 || el.getBoundingClientRect().left< -1).filter(el=>getComputedStyle(el).display!=='none' && !el.closest('.modal,template')).slice(0,8).map(el=>el.tagName+'.'+el.className)})));
   if(shot)await page.screenshot({path:path.join(out,`${screen.replace('/','-')}-${width}${query?'-'+query.replace(/[^A-Za-z0-9]/g,''):''}.png`),fullPage:true});
  }else result.error=(await page.locator('body').innerText()).slice(0,1800);
  result.errors=[...errors];cases.push(result);console.log(JSON.stringify({screen,width,status:result.status,overflow:result.overflow,errors:result.errors,duplicateIds:result.duplicateIds}));
 };
 try {
  for(const screen of screens)for(const width of [1366,360])await run(screen,width);
  const types=['Inventory','Purchase','Sale','Sorting','Production','Waste','Expense','Balances','Payroll','Cheque','Association','Prices','Attendance','Advance'];
  for(const type of types)for(const width of [1366,360])await run('Reports/Index',width,`&type=${type}`, 'Owner',false);
  for(const section of ['Material','Source','Monthly','Prices','Valuation','Expenses'])for(const width of [1366,360])await run('Reports/Profitability',width,`&section=${section}`, 'Owner',false);
  for(const [screen,state] of [['Items/Index','empty'],['Attendance/Day','empty'],['Attendance/Edit','locked'],['Attendance/Edit','invalid'],['FinancialCorrections/Reverse','blocked'],['FinancialCorrections/Reverse','completed'],['Associations/Delete','installment'],['Purchases/Details','cancelled'],['Sales/Details','cancelled'],['Payroll/Details','finalized'],['Payroll/Details','paid'],['Payroll/Details','legacy'],['Operations/Index','selected'],['Purchases/Create','invalid']])for(const width of [1366,360])await run(screen,width,`&state=${state}`,'Owner',false);
  for(const module of ['Items','Suppliers','Customers','Workers','ProductionStages','ExpenseCategories'])for(const width of [1366,360])await run(`${module}/Edit`,width,'&state=create','Owner',false);
  for(const width of [1366,360]) { await run('Accounts/Index',width,'&tab=suppliers','Owner',false);await run('Operations/Index',width,'&state=consumed','Owner',false); }
  for(const kind of ['WorkerAdvance','AssociationPayment'])for(const state of ['eligible','blocked','completed'])for(const width of [1366,360])await run('FinancialCorrections/Reverse',width,`&kind=${kind}&state=${state}`,'Owner',false);
  for(const role of ['Admin','Employee','Anonymous'])for(const width of [1366,360,768,1024])await run(role==='Anonymous'?'Account/Login':'Inventory/Details',width,'',role,false);
 } finally {
  fs.writeFileSync(path.join(out,'browser-checks.json'),JSON.stringify(cases,null,2));
  await browser.close();
 }
 const bad=cases.filter(c=>c.status!==200 || c.overflow || c.errors.length || c.duplicateIds?.length || !c.rtl || !c.postTokens);
 assert.equal(bad.length,0,JSON.stringify(bad,null,2));
 console.log(`PASS: ${cases.length} compiled Razor viewport/state cases; no POST/DB executed`);
})();
