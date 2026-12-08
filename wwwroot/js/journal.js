// TASK-051 manual journal entry: live balance check (the server validates again).
(function () {
    const form = document.getElementById('manual-journal');
    if (!form) return;
    const body = document.getElementById('journal-lines');
    const value = input => { const n = parseFloat((input.value || '').replace(',', '.')); return isNaN(n) ? 0 : Math.round(n * 100); };
    function renumber() {
        body.querySelectorAll('tr.journal-line').forEach((row, i) => row.querySelectorAll('[name]').forEach(el => el.name = el.name.replace(/Lines\[\d+\]/, 'Lines[' + i + ']')));
    }
    function update() {
        let debit = 0, credit = 0, invalid = false;
        body.querySelectorAll('tr.journal-line').forEach(row => {
            const d = value(row.querySelector('.journal-debit')), c = value(row.querySelector('.journal-credit'));
            if (d > 0 && c > 0) invalid = true;
            debit += d; credit += c;
        });
        document.getElementById('journal-debit-total').textContent = (debit / 100).toFixed(2);
        document.getElementById('journal-credit-total').textContent = (credit / 100).toFixed(2);
        const status = document.getElementById('journal-balance');
        const ok = debit > 0 && debit === credit && !invalid;
        status.textContent = invalid ? 'كل سطر مدين أو دائن فقط' : ok ? 'القيد متوازن' : 'القيد غير متوازن: الفرق ' + (Math.abs(debit - credit) / 100).toFixed(2);
        status.className = ok ? 'text-success' : 'text-danger';
        document.getElementById('journal-submit').disabled = !ok;
    }
    document.getElementById('journal-add').addEventListener('click', () => {
        const rows = body.querySelectorAll('tr.journal-line');
        const copy = rows[rows.length - 1].cloneNode(true);
        copy.querySelectorAll('input').forEach(x => x.value = '');
        copy.querySelectorAll('select').forEach(x => x.selectedIndex = 0);
        body.appendChild(copy);
        renumber(); update();
    });
    body.addEventListener('click', e => {
        if (!e.target.classList.contains('journal-remove')) return;
        if (body.querySelectorAll('tr.journal-line').length > 2) { e.target.closest('tr').remove(); renumber(); update(); }
    });
    body.addEventListener('input', update);
    update();
})();
