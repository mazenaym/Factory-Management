(() => {
    const page = document.querySelector('.att-day');
    if (!page) return;
    const rows = Array.from(page.querySelectorAll('.att-register .att-row:not(.att-done)'));
    const nonWorking = ['Absent', 'PaidLeave', 'UnpaidLeave', 'Holiday'];
    const baseRecorded = Number(page.dataset.recorded || 0);
    const basePresent = Number(page.dataset.recordedPresent || 0);
    const presentEl = document.getElementById('att-present');
    const recordedEl = document.getElementById('att-recorded');

    const refresh = row => {
        const checked = row.querySelector('input[type=radio]:checked');
        const status = checked ? checked.value : '';
        row.dataset.status = status;
        row.querySelectorAll('[data-work]').forEach(input => {
            input.disabled = nonWorking.includes(status);
            if (input.disabled) input.value = '';
        });
    };
    const count = () => {
        const marked = rows.filter(row => row.dataset.status);
        if (recordedEl) recordedEl.textContent = baseRecorded + marked.length;
        if (presentEl) presentEl.textContent = basePresent + marked.filter(row => row.dataset.status === 'Present' || row.dataset.status === 'PartialDay').length;
    };

    rows.forEach(row => {
        refresh(row);
        row.addEventListener('change', event => {
            if (event.target.matches('input[type=radio]')) { refresh(row); count(); }
        });
        row.querySelector('.att-clear')?.addEventListener('click', () => {
            row.querySelectorAll('input[type=radio]').forEach(radio => { radio.checked = false; });
            refresh(row); count();
        });
    });
    count();

    document.getElementById('att-all-present')?.addEventListener('click', () => {
        rows.forEach(row => {
            const present = row.querySelector('input[type=radio][value=Present]');
            if (present) present.checked = true;
            refresh(row);
        });
        count();
    });
})();
