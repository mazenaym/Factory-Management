/* Presentation only: no values, names, validation rules or submission handlers change. */
(() => {
    let serial = 0;
    const prepare = root => {
        root.querySelectorAll('.ledger-page table').forEach(table => {
            const headings = [...table.querySelectorAll('thead th')].map(h => h.textContent.trim() || 'الإجراء');
            table.setAttribute('role', 'table');
            if (headings.length >= 10) {
                table.classList.add('ledger-dense-table');
                const region = table.closest('.table-responsive');
                if (region) { region.tabIndex = 0; region.setAttribute('role', 'region'); region.setAttribute('aria-label', 'جدول البيانات الكامل؛ يمكن التمرير أفقياً'); }
            }
            table.querySelectorAll('thead,tbody').forEach(group => group.setAttribute('role', 'rowgroup'));
            table.querySelectorAll('tr').forEach(row => row.setAttribute('role', 'row'));
            table.querySelectorAll('thead th').forEach(h => { h.setAttribute('scope', 'col'); h.setAttribute('role', 'columnheader'); });
            table.querySelectorAll('tbody tr').forEach(row => {
                [...row.cells].forEach((cell, i) => {
                    cell.setAttribute('role', 'cell');
                    if (cell.colSpan === 1) cell.dataset.label = headings[i] || 'البيانات';
                });
            });
        });
        root.querySelectorAll('.ledger-page label:not([for])').forEach(label => {
            if (label.querySelector('input')) return;
            let control = label.nextElementSibling;
            if (control?.matches('input[type=search]')) control = control.nextElementSibling;
            if (!control?.matches('input:not([type=hidden]),select,textarea')) return;
            if (!control.id) {
                do { control.id = `ledger-field-${++serial}`; } while (document.querySelectorAll(`[id="${control.id}"]`).length > 1);
            }
            label.htmlFor = control.id;
        });
    };
    prepare(document);
    const inlineSelection = new WeakMap();
    document.addEventListener('shown.bs.modal', event => {
        const form = event.target.querySelector('[data-inline-party]');
        if (form) inlineSelection.set(event.target, document.getElementById(form.dataset.targetSelect)?.value);
    });
    document.addEventListener('hidden.bs.modal', event => {
        const form = event.target.querySelector('[data-inline-party]');
        if (!form) return;
        const select = document.getElementById(form.dataset.targetSelect);
        // Bootstrap returns focus to the opener after its transition. A successful
        // inline creation returns focus to the newly selected party instead.
        if (select && inlineSelection.has(event.target) && select.value !== inlineSelection.get(event.target)) queueMicrotask(() => select.focus());
        inlineSelection.delete(event.target);
    });
    document.querySelectorAll('.ledger-record,.ledger-trace,.ledger-payroll').forEach(screen => {
        const sections = [...screen.querySelectorAll('h2')].filter(h => !h.closest('.modal'));
        if (sections.length < 3) return;
        const nav = document.createElement('nav');
        nav.className = 'ledger-page-index'; nav.setAttribute('aria-label', 'أقسام السجل');
        sections.forEach((heading, i) => {
            if (!heading.id) heading.id = `ledger-section-${i}-${screen.dataset.screen.replace('/', '-')}`;
            heading.tabIndex = -1;
            const link = document.createElement('a');link.href = `#${heading.id}`;link.textContent = heading.textContent;
            link.addEventListener('click', () => {
                for (let el = heading.parentElement; el; el = el.parentElement) if (el.tagName === 'DETAILS') el.open = true;
                heading.focus({ preventScroll: true });
            });
            nav.append(link);
        });
        const anchor = screen.querySelector('.ledger-context,.page-heading');
        if (anchor) anchor.after(nav);
    });
    const report = document.querySelector('.ledger-general-filters');
    if (report) {
        const modes = {
            Inventory: ['itemId', 'q'], Balances: ['to', 'partyId', 'q'],
            Expense: ['from', 'to', 'categoryId', 'q'], Attendance: ['from', 'to', 'workerId'],
            Advance: ['from', 'to', 'workerId'], Payroll: ['from', 'to'],
            Cheque: ['from', 'to', 'partyId', 'status'], Association: ['from', 'to'],
            Prices: ['from', 'to', 'itemId'], Waste: ['from', 'to', 'partyId', 'q']
        };
        const fields = [...report.querySelectorAll(':scope > .row > div')];
        const main = report.querySelector(':scope > .row');
        const extra = document.createElement('details');
        extra.className = 'ledger-filter-secondary';
        const title = document.createElement('summary');
        title.textContent = 'مرشحات لا تستخدمها خدمة التقرير المختار';
        const group = document.createElement('div');
        group.className = 'row';
        extra.append(title, group);
        const arrange = type => {
            const active = modes[type] || ['from', 'to', 'itemId', 'partyId', 'q'];
            fields.forEach(field => {
                const name = field.querySelector('input,select')?.name;
                (name && name !== 'type' && !active.includes(name) ? group : main).append(field);
            });
            if ([...group.querySelectorAll('input,select')].some(f => f.value)) extra.open = true;
        };
        main.after(extra);
        arrange(report.dataset.reportType);
        const status = document.createElement('p'); status.className = 'muted'; status.setAttribute('role', 'status');
        extra.after(status);
        report.querySelector('[name=type]').addEventListener('change', event => {
            arrange(event.target.value);
            status.textContent = 'المرشحات للتقرير المختار. النتائج ونطاقها أعلاه تبقى كما هي حتى الضغط على عرض التقرير.';
        });
        // Preserve selected ignored query values visibly, even though the service ignores them.
        if ([...group.querySelectorAll('input,select')].some(f => f.value)) extra.open = true;
    }
    // Indexed row scripts own binding and IDs; re-associate labels after their updates.
    new MutationObserver(records => {
        if (records.some(r => r.addedNodes.length)) prepare(document);
    }).observe(document.body, { childList: true, subtree: true });
    const summary = document.querySelector('.validation-summary-errors');
    if (summary) { summary.tabIndex = -1; summary.setAttribute('role', 'alert'); summary.focus(); }
    let printDetails = null;
    window.addEventListener('beforeprint', () => {
        if (printDetails !== null) return;
        printDetails = [...document.querySelectorAll('.ledger-page details:not([open])')];
        printDetails.forEach(d => { d.open = true; });
    });
    window.addEventListener('afterprint', () => {
        printDetails?.forEach(d => { d.open = false; });
        printDetails = null;
    });
})();
