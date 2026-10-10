(async () => {
    // Older running Razor builds may not yet include the shared formatter in the layout.
    // Resolve from this script URL so virtual application paths also work.
    if (!window.DecimalFormatting) await import(new URL("decimal-format.js", document.currentScript.src).href);
    const form = document.querySelector('#workflow');
    if (!form) return;
    const rows = () => [...form.querySelectorAll('#lines > .line-row, #waste-lines > .line-row')];
    const number = element => Number(DecimalFormatting.inputValue(element) || 0);
    const show = (id, value) => { const output = document.getElementById(id); if (output) output.textContent = DecimalFormatting.display(value); };
    function renumber() {
        rows().forEach((row, index) => {
            row.querySelectorAll('.allocation-row').forEach((allocation, allocationIndex) => allocation.querySelectorAll('[name]').forEach(element => element.name = element.name.replace(/Allocations\[\d+\]/, `Allocations[${allocationIndex}]`)));
            row.querySelectorAll('[name]').forEach(element => {
                element.name = element.name.replace(/Lines\[\d+\]/, `Lines[${index}]`);
                element.id = element.name.replace(/[^a-zA-Z0-9_]/g, '_');
                const label = element.parentElement.querySelector(':scope > label');
                if (label) label.htmlFor = element.id;
            });
        });
        form.querySelectorAll('#inputs > .input-row').forEach((row, index) => row.querySelectorAll('[name]').forEach(element => {
            element.name = element.name.replace(/Inputs\[\d+\]/, `Inputs[${index}]`);
            element.id = element.name.replace(/[^a-zA-Z0-9_]/g, '_');
            const label = element.parentElement.querySelector(':scope > label');
            if (label) label.htmlFor = element.id;
        }));
        calculate();
    }
    function calculate() {
        let total = 0;
        rows().forEach(row => {
            const amount = Math.round(number(row.querySelector('.quantity')) * number(row.querySelector('.price')) * 100) / 100;
            total += amount;
            const output = row.querySelector('.line-total');
            if (output) output.textContent = DecimalFormatting.display(amount);
        });
        show('document-total', total, 2);
        show('remaining-total', total - number(form.querySelector('[name="Paid"]')), 2);
        if (!form.hasAttribute('data-transformation')) return;
        let input = 0;
        form.querySelectorAll('#inputs > .input-row').forEach(row => {
            const select = row.querySelector('.batch-select');
            const option = select.selectedOptions[0];
            const quantity = row.querySelector('.input-quantity');
            input += number(quantity);
            const available = Number(option?.dataset.available || 0);
            row.querySelector('.batch-availability').textContent = option?.value ? `متاح ${DecimalFormatting.display(available)} كجم · تاريخ الدفعة ${option.dataset.date}` : '';
            quantity.setCustomValidity(option?.value && number(quantity) > available ? 'الكمية أكبر من المتاح في الدفعة' : '');
        });
        const good = [...form.querySelectorAll('#lines .quantity')].reduce((sum, element) => sum + number(element), 0);
        const sellable = [...form.querySelectorAll('#waste-lines .quantity')].reduce((sum, element) => sum + number(element), 0);
        const discarded = number(form.querySelector('[name="WasteKg"]'));
        const difference = Math.round((input - good - sellable - discarded) * 1000) / 1000;
        show('mass-input', input); show('mass-good', good); show('mass-waste', sellable + discarded); show('mass-difference', difference);
        show('yield-rate', input ? good / input * 100 : 0, 1);
        show('waste-rate', input ? (sellable + discarded) / input * 100 : 0, 1);
        show('manufacturing-total', input * number(form.querySelector('[name="CostPerKg"]')) + number(form.querySelector('[name="OtherDirectCost"]')), 2);
        document.getElementById('mass-difference-card').classList.toggle('unbalanced', difference !== 0);
        const message = document.getElementById('mass-message');
        message.textContent = input <= 0 ? 'اختر الدفعة والكمية الداخلة.' : difference === 0 ? '✓ الأوزان متوازنة وجاهزة للمراجعة.' : difference > 0 ? 'هناك كمية غير موزعة. أكمل الناتج أو سجل الهالك.' : 'الناتج والهالك أكبر من الداخل. راجع الأوزان.';
        message.className = difference !== 0 ? 'text-danger' : 'text-success';
        const waste = form.querySelector('[name="WasteKg"]');
        waste.setCustomValidity(difference !== 0 ? 'يجب أن يساوي الداخل مجموع الناتج والهالك' : '');
        form.querySelector('[name="WasteReason"]').required = discarded > 0;
        const stage = form.querySelector('[name="ProductionStageId"]');
        if (stage) document.getElementById('confirm-transformation').textContent = stage.value ? `تأكيد تشغيل ${stage.selectedOptions[0].textContent}` : 'تأكيد التشغيل';
    }
    function append(templateId, targetId) {
        const template = document.getElementById(templateId);
        document.getElementById(targetId).append(template.content.cloneNode(true));
        renumber();
    }
    function clone(selector) {
        const root = document.querySelector(selector);
        const first = root.firstElementChild;
        if (!first) { if (selector === '#lines') append('output-template', 'lines'); return; }
        const row = first.cloneNode(true);
        row.querySelectorAll('input').forEach(input => { input.value = ''; if (input.hasAttribute('data-decimal-input')) { input.dataset.preciseValue = ''; input.dataset.displayValue = ''; } input.setCustomValidity(''); });
        row.querySelectorAll('select').forEach(select => select.selectedIndex = 0);
        row.querySelectorAll('.allocation-rows').forEach(list => list.replaceChildren());
        row.querySelectorAll('details').forEach(details => details.open = false);
        root.append(row); renumber();
    }
    document.getElementById('add-line')?.addEventListener('click', () => clone('#lines'));
    document.getElementById('add-input')?.addEventListener('click', () => clone('#inputs'));
    document.getElementById('add-waste')?.addEventListener('click', () => append('waste-template', 'waste-lines'));
    form.addEventListener('click', event => {
        const remove = event.target.closest('.remove-row');
        if (remove) {
            const row = remove.closest('.allocation-row,.line-row,.input-row');
            if (row.matches('.allocation-row') || (row.matches('.line-row') ? rows().length > 1 : row.parentElement.children.length > 1)) row.remove();
            renumber();
        }
        if (event.target.closest('.add-allocation')) {
            const list = event.target.closest('details').querySelector('.allocation-rows');
            const row = document.createElement('div');
            row.className = 'input-row allocation-row';
            row.innerHTML = '<div><label>الدفعة</label><select name="Lines[0].Allocations[0].BatchId" class="form-select">' + document.getElementById('batch-options').innerHTML + '</select></div><div><label>كجم</label><input name="Lines[0].Allocations[0].Quantity" type="number" step=".001" min=".001" class="form-control"></div><button type="button" class="btn btn-outline-danger remove-row">حذف</button>';
            list.append(row); renumber();
        }
    });
    form.addEventListener('input', calculate);
    form.addEventListener('change', calculate);
    form.addEventListener('submit', () => {
        // Empty optional allocations use FIFO. Do not post an empty decimal to MVC.
        form.querySelectorAll('.allocation-row').forEach(row => {
            const quantity = row.querySelector('input[type="number"]');
            if (quantity && quantity.value === '') row.remove();
        });
        renumber();
    });
    // Renumber separate normal/waste sections before MVC binding.
    renumber();
})();
