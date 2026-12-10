document.addEventListener('click', event => {
    // [data-confirm] is handled by app-shell.js (styled dialog); fall back to the native prompt if the shell is absent.
    const confirmButton = event.target.closest('[data-confirm]:not(form)');
    if (confirmButton && !window.appConfirm && !confirm(confirmButton.dataset.confirm)) event.preventDefault();
    const toggle = event.target.closest('.nav-toggle');
    if (toggle && !document.body.classList.contains("factory-ui")) {
        const collapsed = document.body.classList.toggle('nav-collapsed');
        toggle.setAttribute('aria-expanded', String(!collapsed));
    }
    if (event.target.closest('#all-present')) {
        document.querySelectorAll('.attendance-roster input[type="radio"][value="Present"]').forEach(input => { input.checked = true; });
    }
});
// Keep native selects accessible, with a search field that narrows their options.
document.querySelectorAll('[data-filter-select]').forEach(search => {
    const select = document.getElementById(search.dataset.filterSelect);
    if (!select) return;
    let options = Array.from(select.options).map(option => option.cloneNode(true));
    const filter = () => {
        const selected = select.value;
        const term = search.value.trim().toLocaleLowerCase();
        select.replaceChildren(...options.filter(option => !option.value || option.value === selected || option.textContent.toLocaleLowerCase().includes(term)).map(option => option.cloneNode(true)));
        select.value = selected;
    };
    search.addEventListener('input', filter);
    select.addEventListener('options-updated', () => {
        search.value = '';
        const added = Array.from(select.options).filter(option => !options.some(existing => existing.value === option.value));
        options.push(...added.map(option => option.cloneNode(true)));
        filter();
    });
});
document.querySelectorAll('[data-inline-party]').forEach(form => {
    form.addEventListener('submit', async event => {
        event.preventDefault();
        const button = form.querySelector('button[type="submit"],button:not([type])');
        const error = form.querySelector('[data-inline-error]');
        button.disabled = true;
        error.classList.add('d-none');
        try {
            const response = await fetch(form.action, { method: 'POST', body: new FormData(form), headers: { 'Accept': 'application/json' } });
            const result = await response.json();
            if (!response.ok) throw new Error((result.errors || ['تعذر الحفظ، راجع البيانات']).join(' '));
            const select = document.getElementById(form.dataset.targetSelect);
            select.add(new Option(result.name, result.id, true, true));
            select.dispatchEvent(new Event('options-updated'));
            bootstrap.Modal.getInstance(form.closest('.modal')).hide();
            form.reset();
            select.focus();
        } catch (reason) {
            error.textContent = reason.message || 'تعذر الاتصال. راجع القائمة قبل إعادة المحاولة.';
            error.classList.remove('d-none');
        } finally { button.disabled = false; }
    });
});
// Alert links open the exact cheque/association disclosure.
if (location.hash) {
    const target = document.getElementById(location.hash.slice(1));
    if (target instanceof HTMLDetailsElement) target.open = true;
}
// Do not hide validation failures inside optional sections.
document.querySelectorAll('details').forEach(details => {
    if (details.querySelector('.input-validation-error')) details.open = true;
});

// Show native browser validation in Arabic, including dynamically added fields.
(() => {
    let nextId = 0;
    const pending = new WeakSet();
    const tracked = new WeakMap();
    const fields = form => [...form.elements].filter(field => field.willValidate);
    const openParents = field => {
        for (let parent = field.parentElement; parent; parent = parent.parentElement)
            if (parent.tagName === 'DETAILS') parent.open = true;
    };
    const label = field => field.labels?.[0]?.textContent.trim()
        || field.closest('div')?.querySelector(':scope > label')?.textContent.trim()
        || field.getAttribute('aria-label') || field.placeholder || 'الحقل';
    const message = field => {
        const validity = field.validity;
        if (validity.customError) return field.validationMessage;
        if (validity.valueMissing) return field.type === 'checkbox' || field.type === 'radio' || field.tagName === 'SELECT'
            ? 'اختر قيمة لهذا الحقل.' : 'هذا الحقل مطلوب.';
        if (validity.badInput) return 'أدخل رقماً صحيحاً.';
        if (validity.typeMismatch) return field.type === 'email' ? 'أدخل بريداً إلكترونياً صحيحاً.' : 'أدخل قيمة صحيحة.';
        if (validity.rangeUnderflow) return `القيمة يجب أن تكون ${field.min} أو أكثر.`;
        if (validity.rangeOverflow) return `القيمة يجب أن تكون ${field.max} أو أقل.`;
        if (validity.stepMismatch) return `أدخل قيمة بفواصل ${field.step} ابتداءً من ${field.min || field.getAttribute('value') || '0'}.`;
        if (validity.tooLong) return `الحد الأقصى ${field.maxLength} حرفاً.`;
        if (validity.tooShort) return `أدخل ${field.minLength} حروف على الأقل.`;
        if (validity.patternMismatch) return field.title || 'صيغة القيمة غير صحيحة.';
        return 'راجع قيمة هذا الحقل.';
    };
    const clear = field => {
        const error = tracked.get(field);
        if (!error) return;
        error.element.remove();
        field.classList.remove('is-invalid');
        if (error.invalid === null) field.removeAttribute('aria-invalid');
        else field.setAttribute('aria-invalid', error.invalid);
        const described = (field.getAttribute('aria-describedby') || '').split(/\s+/).filter(id => id && id !== error.element.id);
        if (described.length) field.setAttribute('aria-describedby', described.join(' '));
        else field.removeAttribute('aria-describedby');
        tracked.delete(field);
    };
    const render = (form, focus) => {
        let summary = form.querySelector('[data-client-errors]');
        const invalid = fields(form).filter(field => !field.validity.valid);
        fields(form).forEach(field => {
            clear(field);
            if (field.validity.valid) return;
            openParents(field);
            const error = document.createElement('span');
            error.id = `form-error-${++nextId}`;
            error.className = 'field-validation-error d-block';
            error.textContent = message(field);
            tracked.set(field, { element: error, invalid: field.getAttribute('aria-invalid') });
            field.classList.add('is-invalid');
            field.setAttribute('aria-invalid', 'true');
            field.setAttribute('aria-describedby', `${field.getAttribute('aria-describedby') || ''} ${error.id}`.trim());
            field.insertAdjacentElement('afterend', error);
        });
        if (!invalid.length) { summary?.remove(); return; }
        if (!summary) {
            summary = document.createElement('div');
            summary.dataset.clientErrors = '';
            summary.className = 'validation-summary-errors';
            summary.setAttribute('role', 'alert');
            form.prepend(summary);
        }
        summary.replaceChildren();
        const title = document.createElement('strong');
        title.textContent = 'لم يتم الحفظ. راجع الأخطاء التالية:';
        summary.append(title);
        const list = document.createElement('ul');
        invalid.forEach(field => {
            const item = document.createElement('li');
            const link = document.createElement('button');
            link.type = 'button';
            link.className = 'btn btn-link text-danger p-0 text-start';
            link.textContent = `${label(field)}: ${message(field)}`;
            link.addEventListener('click', () => { openParents(field); field.focus(); field.scrollIntoView({ block: 'center' }); });
            item.append(link); list.append(item);
        });
        summary.append(list);
        if (focus) { invalid[0].focus(); invalid[0].scrollIntoView({ block: 'center' }); }
    };
    document.addEventListener('invalid', event => {
        const form = event.target.form;
        if (!form) return;
        event.preventDefault();
        if (pending.has(form)) return;
        pending.add(form);
        queueMicrotask(() => { pending.delete(form); render(form, true); });
    }, true);
    ['input', 'change'].forEach(type => document.addEventListener(type, event => {
        const form = event.target.form;
        if (form?.querySelector('[data-client-errors]')) queueMicrotask(() => render(form, false));
    }));
    const serverError = document.querySelector('.validation-summary-errors, main > .alert-danger');
    if (serverError && !serverError.matches('[data-client-errors]')) {
        openParents(serverError);
        serverError.setAttribute('role', 'alert');
        serverError.tabIndex = -1;
        serverError.focus();
        serverError.scrollIntoView({ block: 'center' });
    }
})();
// Treasury (TASK-059): show only the accounts that match the chosen payment method and preselect the default account of that type.
// Mapping (same rule as TreasuryService.AccountTypesFor): Cash -> Cash, BankTransfer -> Bank, VodafoneCash -> VodafoneCash, InstaPay -> InstaPay,
// Cheque -> Cash or Bank (cheque module only), Other / empty -> every account.
document.querySelectorAll('[data-cash-account-select]').forEach(select => {
    const method = select.dataset.cashAccountSelect && document.getElementById(select.dataset.cashAccountSelect);
    if (!method) return;
    const types = { Cash: ['Cash'], BankTransfer: ['Bank'], VodafoneCash: ['VodafoneCash'], InstaPay: ['InstaPay'], Cheque: ['Cash', 'Bank'] };
    const sync = (userChange) => {
        const allowed = types[method.value] || null;
        Array.from(select.options).forEach(option => {
            const hidden = !!allowed && !!option.dataset.accountType && !allowed.includes(option.dataset.accountType);
            option.hidden = hidden;
            option.disabled = hidden;
            if (hidden && option.selected) select.value = '';
        });
        if (allowed && (userChange || !select.value)) {
            const preferred = Array.from(select.options).find(o => !o.disabled && o.dataset.default === 'true' && allowed.includes(o.dataset.accountType));
            if (preferred && (userChange || !select.value)) select.value = preferred.value;
        }
    };
    method.addEventListener('change', () => sync(true));
    sync(false);
});
// TASK-059: sections of the treasury account form that apply only to some account types.
document.querySelectorAll('[data-account-form]').forEach(form => {
    const type = form.querySelector('[name="Type"]');
    if (!type) return;
    const sync = () => form.querySelectorAll('[data-for-types]').forEach(section => {
        section.hidden = !section.dataset.forTypes.split(',').includes(type.value);
    });
    type.addEventListener('change', sync);
    sync();
});
