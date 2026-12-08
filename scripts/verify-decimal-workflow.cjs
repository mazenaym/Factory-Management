const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

async function check(formatterInLayout) {
    const events = {};
    const quantity = { value: '500', dataset: {} };
    const price = { value: '7', dataset: {} };
    const paid = { value: '0', dataset: {} };
    const outputs = Object.fromEntries(['document-total', 'remaining-total'].map(id => [id, { textContent: '0' }]));
    const lineTotal = { textContent: '0' };
    const row = {
        querySelectorAll: () => [],
        querySelector: selector => ({ '.quantity': quantity, '.price': price, '.line-total': lineTotal }[selector])
    };
    const form = {
        dataset: {},
        querySelectorAll: selector => selector.startsWith('#lines >') ? [row] : [],
        querySelector: selector => selector === '[name="Paid"]' ? paid : null,
        hasAttribute: () => false,
        addEventListener: (type, handler) => events[type] = handler
    };
    const document = {
        currentScript: { src: 'https://localhost:7212/js/workflow.js?v=test' },
        querySelector: () => form,
        querySelectorAll: () => [],
        getElementById: id => outputs[id] ?? null,
        addEventListener: () => {}
    };
    const context = vm.createContext({ window: {}, document, URL, Number, console, queueMicrotask });
    let loads = 0;
    function loadFormatter() {
        vm.runInContext(fs.readFileSync('wwwroot/js/decimal-format.js', 'utf8'), context);
        // Browser window properties are also available as global identifiers.
        context.DecimalFormatting = context.window.DecimalFormatting;
    }
    if (formatterInLayout) loadFormatter();
    const script = new vm.Script(fs.readFileSync('wwwroot/js/workflow.js', 'utf8'), {
        importModuleDynamically: async url => {
            assert.equal(url, 'https://localhost:7212/js/decimal-format.js');
            loads++;
            loadFormatter();
            const module = new vm.SyntheticModule([], () => {}, { context });
            await module.link(() => {});
            await module.evaluate();
            return module;
        }
    });
    await script.runInContext(context);
    assert.equal(loads, formatterInLayout ? 0 : 1);
    for (const [value, expected] of [[10, '10'], [10.000000, '10'], [1250.500000, '1,250.5'], [10.256, '10.26'], [3585.964912, '3,585.96'], [17.929824, '17.93'], [0, '0']]) {
        assert.equal(context.DecimalFormatting.display(value), expected);
        assert.equal(context.DecimalFormatting.input(value), expected.replaceAll(',', ''));
    }
    assert.equal(lineTotal.textContent, '3,500');
    assert.equal(outputs['document-total'].textContent, '3,500');
    paid.value = '1000'; events.input();
    assert.equal(outputs['remaining-total'].textContent, '2,500');
    quantity.value = '10.256'; price.value = '7.12345'; events.input();
    assert.equal(outputs['document-total'].textContent, '73.06');
    quantity.dataset.preciseValue = '10.256'; quantity.value = '10.26'; events.change();
    assert.equal(outputs['document-total'].textContent, '73.06');
}
(async () => {
    await check(true);
    await check(false);
    console.log('PASS: purchase totals, payments, decimal precision, and formatter loading with old/new layouts');
})().catch(error => { console.error(error); process.exitCode = 1; });
