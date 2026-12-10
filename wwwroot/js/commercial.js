// TASK-054: sale / purchase forms. Prefills the unit price from the party's price list (or the default list) and the
// party's default payment term. A price typed by the user is never overwritten; the server re-resolves the list price
// at posting and records whether the line came from the list or was entered manually.
(() => {
    const form = document.querySelector('#workflow[data-quote-url]');
    if (!form) return;
    const party = form.querySelector(`[name="${form.dataset.partyField}"]`);
    const term = form.querySelector('[name="PaymentTermId"]');
    const date = form.querySelector('[name="Date"]');
    const value = element => window.DecimalFormatting ? DecimalFormatting.inputValue(element) : element.value;
    // An empty or zero price that the user has not typed is still open for the list price.
    const open = input => input.dataset.auto === '1' || value(input) === '' || (input.dataset.typed !== '1' && Number(value(input)) === 0);
    const setPrice = (input, price) => {
        input.dataset.preciseValue = String(price);
        input.value = window.DecimalFormatting ? DecimalFormatting.input(price) : String(price);
        input.dataset.displayValue = input.value;
        input.dataset.auto = '1';
        input.dispatchEvent(new Event('input', { bubbles: true }));
    };
    async function quote(row) {
        const item = row.querySelector('select[name$=".ItemId"]');
        const quantity = row.querySelector('.quantity');
        const price = row.querySelector('.price');
        const hint = row.querySelector('.price-source');
        if (!item?.value || !price || !open(price)) return;
        const query = new URLSearchParams({ kind: form.dataset.priceKind, partyId: party?.value || '', itemId: item.value, quantity: value(quantity) || '0', date: date?.value || '' });
        try {
            const response = await fetch(`${form.dataset.quoteUrl}?${query}`, { headers: { Accept: 'application/json' } });
            if (!response.ok) return;
            const result = await response.json();
            if (!open(price)) return;
            if (result.found) setPrice(price, result.price);
            if (hint) hint.textContent = result.found ? `من القائمة: ${result.list}` : 'لا يوجد سعر في القائمة';
        } catch { /* the user can always type the price */ }
    }
    const allRows = () => [...form.querySelectorAll('#lines > .line-row')];
    form.addEventListener('input', event => {
        if (event.target.matches('.price') && event.isTrusted) {
            event.target.dataset.auto = '';
            event.target.dataset.typed = '1';
            const hint = event.target.closest('.line-row')?.querySelector('.price-source');
            if (hint) hint.textContent = 'سعر يدوي';
        }
    });
    form.addEventListener('change', event => {
        const row = event.target.closest('.line-row');
        if (row && (event.target.matches('select[name$=".ItemId"]') || event.target.matches('.quantity'))) quote(row);
    });
    async function partyChanged() {
        allRows().forEach(quote);
        if (!term || !party?.value || !form.dataset.defaultsUrl || term.dataset.touched) return;
        try {
            const response = await fetch(`${form.dataset.defaultsUrl}?partyId=${encodeURIComponent(party.value)}`, { headers: { Accept: 'application/json' } });
            if (response.ok) term.value = (await response.json()).paymentTermId ?? '';
        } catch { }
    }
    term?.addEventListener('change', () => term.dataset.touched = '1');
    party?.addEventListener('change', partyChanged);
    date?.addEventListener('change', () => allRows().forEach(quote));
})();
