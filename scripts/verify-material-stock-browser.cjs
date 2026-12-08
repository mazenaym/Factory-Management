const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');
const base = process.env.MATERIAL_STOCK_BASE;
if (!base) throw new Error('Run via verify-material-stock-http.py with MATERIAL_STOCK_BROWSER=1.');
const raw = process.env.MATERIAL_STOCK_RAW;
const finished = process.env.MATERIAL_STOCK_FINISHED;
(async () => {
    const browser = await chromium.launch({headless:true, executablePath:process.env.LEDGER_BROWSER_PATH || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
    const page = await browser.newPage();
    const errors=[];
    page.on('pageerror', error=>{errors.push(error.message);console.error('PAGE ERROR: '+error.message);});
    let checks=0;
    const check=(ok,label)=>{assert.ok(ok,label);checks++;console.log('PASS BROWSER: '+label);};
    const go=async url=>{const response=await page.goto(base+url);check(response.status()===200,'renders '+url);};
    const number=async (locator,value)=>{await locator.focus();await locator.fill(value);};
    const settled=()=>page.waitForFunction(()=>!document.querySelector('#workflow [name="Date"]')?.validationMessage);
    const out=path.resolve('docs/material-stock/previews');
    fs.mkdirSync(out,{recursive:true});
    try {
        await go('/Account/Login');
        await page.locator('[name="Email"]').fill('admin@factory.local');
        await page.locator('[name="Password"]').fill('Factory-Dev!2026');
        await Promise.all([page.waitForURL(base+'/'),page.locator('button[type="submit"]').click()]);
        for (const width of [1366,390]) {
            await page.setViewportSize({width,height:900});
            for (const [name,url] of [['inventory','/Inventory?q=HTTP-MS-RAW'],['operations','/Operations?itemId='+raw],['sorting','/Sorting/Create?itemId='+raw],['sales','/Sales/Create?itemId='+finished]]) {
                await go(url); await settled();
                await page.evaluate(()=>document.fonts.ready);
                check(await page.locator('h1').count()===1,'single page heading '+name+' '+width);
                check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'no page overflow '+name+' '+width);
                await page.screenshot({path:path.join(out,`${name}-${width}.png`),fullPage:true});
            }
        }
        await go('/Sorting/Create?itemId='+raw); await settled();
        await page.locator('[name="Date"]').fill('2040-10-03'); await page.locator('[name="Date"]').dispatchEvent('change'); await settled();
        check(await page.locator('.material-select option:checked').getAttribute('data-available')==='150','selected material shows all 150 remaining KG');
        await number(page.locator('[name="Inputs[0].Quantity"]'),'100');
        await page.locator('summary').filter({hasText:'إضافة كمية من مادة أخرى'}).click();
        await page.locator('#add-input').click();
        await page.locator('[name="Inputs[1].ItemId"]').selectOption(raw);
        await number(page.locator('[name="Inputs[1].Quantity"]'),'60');
        check(await page.locator('[name="Inputs[1].ItemId"]').evaluate(x=>!x.checkValidity()),'duplicate transformation material is rejected');
        check(await page.locator('[name="Inputs[1].Quantity"]').evaluate(x=>!x.checkValidity()),'combined material quantity above availability is rejected');
        const posted=await page.locator('#workflow').evaluate(f=>[...new FormData(f).keys()]);
        check(posted.includes('Inputs[0].ItemId') && posted.includes('Inputs[1].ItemId') && !posted.some(x=>x.includes('BatchId')),'added rows bind material IDs without source IDs');
        await page.locator('#inputs > .input-row').last().locator('.remove-row').click();
        check(await page.locator('#inputs > .input-row').count()===1,'removing input renumbers remaining material rows');
        await page.locator('[name="Date"]').fill('2040-10-01');await page.locator('[name="Date"]').dispatchEvent('change');await settled();
        check(await page.locator('.material-select option:checked').getAttribute('data-available')==='0','earlier date cannot use later remaining receipt');
        await go('/Sales/Create?itemId='+finished);await settled();
        await page.locator('[name="Date"]').fill('2040-10-06');await page.locator('[name="Date"]').dispatchEvent('change');await settled();
        check(await page.locator('.material-select option:checked').getAttribute('data-available')==='450','sale displays finished material available balance');
        check(await page.locator('[name*="Allocations"], #batch-options, .add-allocation').count()===0,'manual source allocations are absent');
        await number(page.locator('[name="Lines[0].Quantity"]'),'300');
        await number(page.locator('[name="Lines[0].UnitPrice"]'),'30');
        await page.locator('#add-line').click();await page.locator('[name="Lines[1].ItemId"]').selectOption(finished);
        await number(page.locator('[name="Lines[1].Quantity"]'),'200');
        check(await page.locator('[name="Lines[1].Quantity"]').evaluate(x=>!x.checkValidity()),'repeated sale lines cannot exceed total stock');
        await number(page.locator('[name="Lines[1].Quantity"]'),'100');
        await number(page.locator('[name="Lines[1].UnitPrice"]'),'30');
        check(await page.locator('[name="Lines[1].Quantity"]').evaluate(x=>x.checkValidity()),'reducing quantity clears material stock error');
        check(await page.locator('#document-total').innerText()==='12,000','sale totals still calculate after adding material lines');
        await page.locator('[name="Date"]').fill('2040-10-04');await page.locator('[name="Date"]').dispatchEvent('change');await settled();
        check(await page.locator('[name="Lines[0].Quantity"]').evaluate(x=>!x.checkValidity()),'changing sale date revalidates quantity against eligible stock');
        check(errors.length===0,'no browser JavaScript errors: '+errors.join('; '));
        console.log(`${checks} material stock browser checks passed.`);
    } finally {await browser.close();}
})().catch(error=>{console.error(error);process.exitCode=1;});
