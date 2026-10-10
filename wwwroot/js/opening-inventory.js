(async () => {
    // Older running Razor builds may not yet include the shared formatter in the layout.
    // Resolve from this script URL so virtual application paths also work.
    if (!window.DecimalFormatting) await import(new URL("decimal-format.js", document.currentScript.src).href);
    const quantity = document.getElementById('Quantity');
    const cost = document.getElementById('HistoricalCost');
    const unit = document.getElementById('opening-unit-cost');
    function update() {
        const kg = Number(DecimalFormatting.inputValue(quantity));
        const total = Number(DecimalFormatting.inputValue(cost));
        unit.textContent = kg > 0 && cost.value !== '' && total >= 0
            ? DecimalFormatting.display(total / kg) : '—';
    }
    quantity.addEventListener('input', update);
    cost.addEventListener('input', update);
    update();
})();
