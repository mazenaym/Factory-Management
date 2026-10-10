(() => {
    const quantity = document.getElementById('Quantity');
    const cost = document.getElementById('HistoricalCost');
    const unit = document.getElementById('opening-unit-cost');
    function update() {
        const kg = Number(quantity.value);
        const total = Number(cost.value);
        unit.textContent = kg > 0 && cost.value !== '' && total >= 0
            ? (total / kg).toLocaleString('ar-EG', { maximumFractionDigits: 6 }) : '—';
    }
    quantity.addEventListener('input', update);
    cost.addEventListener('input', update);
    update();
})();
