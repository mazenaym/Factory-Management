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
        let total = 0, gross = 0;
        rows().forEach(row => {
            const lineGross = Math.round(number(row.querySelector('.quantity')) * number(row.querySelector('.price')) * 100) / 100;
            // TASK-054 preview only; the server recalculates discounts when saving.
            const percent = row.querySelector('.discount-percent'), fixed = row.querySelector('.discount-amount');
            const discount = percent && number(percent) > 0 ? Math.round(lineGross * number(percent)) / 100 : fixed ? number(fixed) : 0;
            const amount = lineGross - discount;
            gross += lineGross;
            total += amount;
            const output = row.querySelector('.line-total');
            if (output) output.textContent = DecimalFormatting.display(amount);
        });
        const header = form.querySelector('[name="DocumentDiscountAmount"]');
        if (header) total -= number(header);
        show('gross-total', gross);
        show('discount-total', gross - total);
        show('document-total', total, 2);
        show('remaining-total', total - number(form.querySelector('[name="Paid"]')), 2);
        const used = new Map();
        form.querySelectorAll('.material-select').forEach(select => {
            const row = select.closest('.input-row,.line-row');
            const quantity = row.querySelector('.input-quantity,.quantity');
            const option = select.selectedOptions[0];
            const available = Number(option?.dataset.available || 0);
            const consumed = (used.get(select.value) || 0) + number(quantity);
            used.set(select.value, consumed);
            row.querySelector('.material-availability').textContent = select.value ? `متاح للمادة حتى تاريخ العملية ${DecimalFormatting.display(available)} كجم` : '';
            quantity.setCustomValidity(select.value && consumed > available ? 'مجموع الكمية المطلوبة أكبر من رصيد المادة المتاح حتى تاريخ العملية' : '');
            select.setCustomValidity(form.hasAttribute('data-transformation') && select.value && [...form.querySelectorAll('.material-select')].filter(x => x.value === select.value).length > 1 ? 'المادة مكررة؛ اجمع كمياتها في سطر واحد' : '');
        });
        if (!form.hasAttribute('data-transformation')) return;
        let input = 0;
        form.querySelectorAll('#inputs > .input-row').forEach(row => {
            input += number(row.querySelector('.input-quantity'));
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
        message.textContent = input <= 0 ? 'اختر المادة والكمية الداخلة.' : difference === 0 ? '✓ الأوزان متوازنة وجاهزة للمراجعة.' : difference > 0 ? 'هناك كمية غير موزعة. أكمل الناتج أو سجل الهالك.' : 'الناتج والهالك أكبر من الداخل. راجع الأوزان.';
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
        row.querySelectorAll('details').forEach(details => details.open = false);
        root.append(row); renumber();
    }
    document.getElementById('add-line')?.addEventListener('click', () => clone('#lines'));
    document.getElementById('add-input')?.addEventListener('click', () => clone('#inputs'));
    document.getElementById('add-waste')?.addEventListener('click', () => append('waste-template', 'waste-lines'));
    form.addEventListener('click', event => {
        const remove = event.target.closest('.remove-row');
        if (remove) {
            const row = remove.closest('.line-row,.input-row');
            if (row.matches('.line-row') ? rows().length > 1 : row.parentElement.children.length > 1) row.remove();
            renumber();
        }
    });
    form.addEventListener('input', calculate);
    form.addEventListener('change', calculate);
    let refreshVersion = 0;
    async function refreshStock() {
        if (!form.dataset.stockUrl) return;
        const date = form.querySelector('[name="Date"]');
        if (!date?.value) return;
        const version = ++refreshVersion;
        date.setCustomValidity('جارٍ تحديث رصيد المواد');
        try {
            const response = await fetch(`${form.dataset.stockUrl}?date=${encodeURIComponent(date.value)}`, { headers: { Accept: 'application/json' } });
            if (!response.ok) throw new Error('stock unavailable');
            const stock = new Map((await response.json()).map(x => [String(x.itemId), x.quantity]));
            if (version !== refreshVersion) return;
            form.querySelectorAll('.material-select option[value]').forEach(option => {
                if (!option.value) return;
                const available = stock.get(option.value) || 0;
                option.dataset.available = available;
                option.dataset.stockLabel ??= option.textContent.split(' — ')[0];
                option.textContent = `${option.dataset.stockLabel} — ${DecimalFormatting.display(available)} كجم متاح`;
            });
            date.setCustomValidity('');
        } catch {
            if (version !== refreshVersion) return;
            date.setCustomValidity('تعذر تحديث رصيد المواد؛ غيّر التاريخ لإعادة المحاولة أو أعد تحميل الصفحة');
        }
        calculate();
    }
    form.querySelector('[name="Date"]')?.addEventListener('change', refreshStock);
    form.addEventListener('submit', renumber);
    refreshStock();
    // Renumber separate normal/waste sections before MVC binding.
    renumber();
})();
