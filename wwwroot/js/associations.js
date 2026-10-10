(async () => {
    // Older running Razor builds may not yet include the shared formatter in the layout.
    // Resolve from this script URL so virtual application paths also work.
    if (!window.DecimalFormatting) await import(new URL("decimal-format.js", document.currentScript.src).href);
    const modalElement = document.getElementById('association-payment');
    const form = document.getElementById('association-payment-form');
    document.querySelectorAll('[data-association-payment]').forEach(button => {
        button.addEventListener('click', () => {
            form.querySelector('[name="id"]').value = button.dataset.id;
            const amount = form.querySelector('[name="amount"]');
            amount.value = DecimalFormatting.input(button.dataset.remaining);
            amount.max = button.dataset.remaining;
            document.getElementById('association-payment-description').textContent = `${button.dataset.name} · الدور ${button.dataset.period} · مستحق ${button.dataset.due}`;
            document.getElementById('association-payment-remaining').textContent = DecimalFormatting.display(button.dataset.remaining);
            bootstrap.Modal.getOrCreateInstance(modalElement).show();
        });
    });
    form.addEventListener('submit', () => {
        if (form.checkValidity()) form.querySelector('button:not([type])').disabled = true;
    });
    window.addEventListener('pageshow', () => { form.querySelector('button:not([type])').disabled = false; });
    modalElement.addEventListener('shown.bs.modal', () => document.getElementById('association-payment-amount').focus());
    const focus = new URLSearchParams(location.search).get('focusId');
    if (focus && /^\d+$/.test(focus)) document.getElementById(`association-${focus}`)?.scrollIntoView({block:'start'});
})();
