document.addEventListener('click', event => {
    const confirmButton = event.target.closest('[data-confirm]');
    if (confirmButton && !confirm(confirmButton.dataset.confirm)) event.preventDefault();
    const toggle = event.target.closest('.nav-toggle');
    if (toggle) {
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
