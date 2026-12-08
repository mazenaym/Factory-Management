(() => {
    const root = document.getElementById('purchase-expenses');
    if (!root) return;
    function update() {
        let total = 0;
        root.querySelectorAll('[data-expense-row]').forEach((row, index) => {
            row.querySelectorAll('[name]').forEach(input => {
                input.name = input.name.replace(/Expenses\[\d+\]/, `Expenses[${index}]`);
                input.id = input.name.replace(/[^a-zA-Z0-9_]/g, '_');
                const label = input.parentElement.querySelector('label');
                if (label) label.htmlFor = input.id;
            });
            const amount = row.querySelector('[name$=".Amount"]');
            total += Number(window.DecimalFormatting?.inputValue(amount) ?? amount.value) || 0;
        });
        document.getElementById('purchase-expenses-total').textContent = window.DecimalFormatting?.display(total) ?? total.toFixed(2);
    }
    document.getElementById('add-purchase-expense').addEventListener('click', () => {
        root.append(document.getElementById('purchase-expense-template').content.cloneNode(true));
        update();
        root.lastElementChild.querySelector('select').focus();
    });
    root.addEventListener('click', event => {
        const button = event.target.closest('[data-remove-expense]');
        if (button) { button.closest('[data-expense-row]').remove(); update(); }
    });
    root.addEventListener('input', update);
    root.addEventListener('change', update);
    root.closest('form').addEventListener('submit', update);
    update();
})();
