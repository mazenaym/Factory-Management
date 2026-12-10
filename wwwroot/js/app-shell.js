/* TASK-060 application shell. Presentation and keyboard behaviour only: it never changes field
   names, values, validation rules or what a form posts. */
(() => {
    'use strict';
    const $ = (s, r = document) => r.querySelector(s);
    const $$ = (s, r = document) => [...r.querySelectorAll(s)];
    const body = document.body;

    /* ---------- Sidebar: drawer (< 1024px) + collapsible rail (desktop) ---------- */
    const sidebar = $('#main-nav');
    const toggle = $('.app-nav-toggle');
    const overlay = $('.app-drawer-overlay');
    const main = $('.app-main');
    const mobile = matchMedia('(max-width: 1023px)');
    const setDrawer = (open, restoreFocus = false) => {
        open = Boolean(open && mobile.matches && sidebar);
        body.classList.toggle('drawer-open', open);
        toggle?.setAttribute('aria-expanded', String(open));
        if (overlay) overlay.hidden = !open;
        if (sidebar) sidebar.inert = mobile.matches && !open;
        if (main) main.inert = open;
        if (open) $('.app-nav-link.is-active', sidebar)?.scrollIntoView({ block: 'center' }), $('.app-drawer-close', sidebar)?.focus();
        else if (restoreFocus) toggle?.focus();
    };
    toggle?.addEventListener('click', () => setDrawer(!body.classList.contains('drawer-open')));
    $('.app-drawer-close')?.addEventListener('click', () => setDrawer(false, true));
    overlay?.addEventListener('click', () => setDrawer(false, true));
    mobile.addEventListener('change', () => setDrawer(false));
    setDrawer(false);

    const root = document.documentElement;
    const collapseBtn = $('.app-collapse-btn');
    const syncCollapse = () => {
        const collapsed = root.classList.contains('sidebar-collapsed');
        collapseBtn?.setAttribute('aria-pressed', String(collapsed));
        collapseBtn?.setAttribute('aria-label', collapsed ? 'توسيع القائمة' : 'تصغير القائمة');
        collapseBtn?.setAttribute('title', collapsed ? 'توسيع القائمة' : 'تصغير القائمة');
        const label = $('.app-nav-text', collapseBtn || document.createElement('i'));
        if (label) label.textContent = collapsed ? 'توسيع القائمة' : 'تصغير القائمة';
    };
    const setCollapsed = collapsed => {
        root.classList.toggle('sidebar-collapsed', collapsed);
        try { localStorage.setItem('app.sidebar', collapsed ? 'collapsed' : 'expanded'); } catch { /* private mode */ }
        syncCollapse();
    };
    collapseBtn?.addEventListener('click', () => setCollapsed(!root.classList.contains('sidebar-collapsed')));
    syncCollapse();

    $$('.app-nav-group').forEach(group => {
        if (group.querySelector('.app-nav-link.is-active')) group.classList.add('is-current');
        const btn = $('.app-nav-group-btn', group);
        btn.addEventListener('click', () => {
            // In the icon rail a group click expands the rail and opens that group.
            if (!mobile.matches && root.classList.contains('sidebar-collapsed')) setCollapsed(false);
            const open = !group.classList.contains('is-open');
            group.classList.toggle('is-open', open);
            btn.setAttribute('aria-expanded', String(open));
        });
    });

    /* ---------- Dropdown menus (+ جديد, user) ---------- */
    const closeMenus = except => $$('[data-menu]').forEach(menu => {
        if (menu === except) return;
        const panel = $('.app-menu-panel', menu); const btn = $('[aria-haspopup=menu]', menu);
        if (panel && !panel.hidden) { panel.hidden = true; btn.setAttribute('aria-expanded', 'false'); }
    });
    $$('[data-menu]').forEach(menu => {
        const btn = $('[aria-haspopup=menu]', menu); const panel = $('.app-menu-panel', menu);
        const items = () => $$('[role=menuitem]', panel);
        btn.addEventListener('click', () => {
            const open = panel.hidden;
            closeMenus(menu);
            panel.hidden = !open; btn.setAttribute('aria-expanded', String(open));
            if (open) items()[0]?.focus();
        });
        panel.addEventListener('keydown', e => {
            const list = items(); const i = list.indexOf(document.activeElement);
            if (e.key === 'ArrowDown') { e.preventDefault(); list[(i + 1) % list.length]?.focus(); }
            if (e.key === 'ArrowUp') { e.preventDefault(); list[(i - 1 + list.length) % list.length]?.focus(); }
            if (e.key === 'Escape') { e.preventDefault(); panel.hidden = true; btn.setAttribute('aria-expanded', 'false'); btn.focus(); }
        });
    });
    document.addEventListener('click', e => { if (!e.target.closest('[data-menu]')) closeMenus(); });

    /* ---------- Command palette (Ctrl+K) ---------- */
    const palette = $('[data-palette]');
    if (palette) {
        const index = JSON.parse($('[data-palette-index]', palette).textContent);
        const input = $('input', palette);
        const list = $('.app-palette-results', palette);
        const norm = s => (s || '').toLowerCase().normalize('NFKD').replace(/[ً-ٰٟ]/g, '')
            .replace(/[أإآٱ]/g, 'ا').replace(/ة/g, 'ه').replace(/ى/g, 'ي').replace(/ؤ/g, 'و').replace(/ئ/g, 'ي').replace(/\s+/g, ' ').trim();
        const entries = [...index.screens.map(x => ({ ...x, kind: 'screen' })), ...index.actions.map(x => ({ ...x, kind: 'action' }))]
            .map(x => ({ ...x, hay: norm([x.label, x.group, ...(x.keywords || [])].join(' ')) }));
        let results = []; let active = 0;
        const esc = s => s.replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
        const score = (entry, q) => {
            if (!q) return entry.kind === 'action' ? 1 : 2;
            const label = norm(entry.label);
            if (label.startsWith(q)) return 100;
            if (label.includes(q)) return 80;
            const words = q.split(' ');
            if (words.every(w => entry.hay.includes(w))) return 50;
            return 0;
        };
        const render = () => {
            const raw = input.value.trim(); const q = norm(raw);
            results = entries.map(e => ({ e, s: score(e, q) })).filter(x => x.s > 0).sort((a, b) => b.s - a.s).slice(0, q ? 9 : 12).map(x => x.e);
            if (raw) {
                const docLike = /^[A-Za-z]{2,4}-?\d/.test(raw);
                const targets = docLike ? index.search.filter(t => /Sales|Purchases/.test(t.href)) : index.search;
                results.push(...targets.map(t => ({ kind: 'search', href: `${t.href}?q=${encodeURIComponent(raw)}`, label: `ابحث عن «${raw}» في ${t.label}`, group: 'بحث' })));
            }
            active = 0;
            if (!results.length) { list.innerHTML = '<li class="app-palette-empty">لا توجد نتائج. جرّب كلمة أخرى.</li>'; return; }
            let lastGroup = null; let html = '';
            results.forEach((r, i) => {
                const heading = r.kind === 'search' ? 'بحث في السجلات' : r.kind === 'action' ? 'إنشاء جديد' : 'الشاشات';
                if (heading !== lastGroup) { html += `<li class="app-palette-heading" role="presentation">${heading}</li>`; lastGroup = heading; }
                const label = esc(r.label);
                html += `<li role="option" id="pal-${i}" data-i="${i}" aria-selected="${i === 0}"><span>${label}</span>${r.kind === 'screen' ? `<small>${esc(r.group)}</small>` : ''}</li>`;
            });
            list.innerHTML = html;
            input.setAttribute('aria-activedescendant', 'pal-0');
        };
        const select = i => {
            const options = $$('[role=option]', list); if (!options.length) return;
            active = (i + options.length) % options.length;
            options.forEach((o, n) => o.setAttribute('aria-selected', String(n === active)));
            options[active].scrollIntoView({ block: 'nearest' });
            input.setAttribute('aria-activedescendant', options[active].id);
        };
        const go = i => { const r = results[i]; if (r) { palette.close(); location.href = r.href; } };
        const open = () => { if (palette.open) return; closeMenus(); setDrawer(false); input.value = ''; render(); palette.showModal(); input.focus(); };
        input.addEventListener('input', render);
        input.addEventListener('keydown', e => {
            if (e.key === 'ArrowDown') { e.preventDefault(); select(active + 1); }
            else if (e.key === 'ArrowUp') { e.preventDefault(); select(active - 1); }
            else if (e.key === 'Enter') { e.preventDefault(); go(active); }
        });
        list.addEventListener('click', e => { const o = e.target.closest('[role=option]'); if (o) go(+o.dataset.i); });
        list.addEventListener('mousemove', e => { const o = e.target.closest('[role=option]'); if (o && +o.dataset.i !== active) select(+o.dataset.i); });
        palette.addEventListener('click', e => { if (e.target === palette) palette.close(); });
        $$('[data-palette-open]').forEach(b => b.addEventListener('click', open));
        document.addEventListener('keydown', e => {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); open(); }
            else if (e.key === '/' && !e.target.closest('input,textarea,select,[contenteditable]')) { e.preventDefault(); open(); }
        });
    }

    /* ---------- Toasts (server TempData + client) ---------- */
    const toasts = $('.app-toasts');
    const dismiss = toast => { toast.classList.add('is-leaving'); setTimeout(() => toast.remove(), 200); };
    const arm = toast => {
        $('.app-toast-close', toast)?.addEventListener('click', () => dismiss(toast));
        if (toast.classList.contains('app-toast-success')) setTimeout(() => dismiss(toast), 6000);
    };
    $$('.app-toast').forEach(arm);
    window.appToast = (message, type = 'success') => {
        if (!toasts) return;
        const t = document.createElement('div');
        t.className = `app-toast app-toast-${type}`; t.setAttribute('role', type === 'error' ? 'alert' : 'status');
        t.innerHTML = '<div class="app-toast-body"></div><button type="button" class="app-toast-close" aria-label="إغلاق الإشعار">✕</button>';
        $('.app-toast-body', t).textContent = message;
        toasts.append(t); arm(t);
    };

    /* ---------- Confirm dialog for destructive actions ([data-confirm]) ---------- */
    const confirmDialog = $('[data-confirm-dialog]');
    window.appConfirm = (message, { danger = true, ok = 'تأكيد' } = {}) => new Promise(resolve => {
        if (!confirmDialog?.showModal) { resolve(window.confirm(message)); return; }
        $('#confirm-text', confirmDialog).textContent = message;
        const okBtn = $('[data-confirm-ok]', confirmDialog);
        okBtn.textContent = ok; okBtn.className = `btn ${danger ? 'btn-danger' : 'btn-primary'}`;
        confirmDialog.returnValue = '';
        confirmDialog.addEventListener('close', () => resolve(confirmDialog.returnValue === 'ok'), { once: true });
        confirmDialog.showModal();
    });
    const confirmed = new WeakSet();
    document.addEventListener('click', e => {
        // Buttons and links carry their own prompt; a form-level prompt is handled on submit below.
        const el = e.target.closest('[data-confirm]:not(form)');
        if (!el) return;
        if (confirmed.has(el)) { confirmed.delete(el); return; }
        e.preventDefault(); e.stopImmediatePropagation();
        appConfirm(el.dataset.confirm, { ok: el.dataset.confirmOk || el.textContent.trim() || 'تأكيد' }).then(ok => {
            if (!ok) return;
            confirmed.add(el);
            const form = el.form || el.closest('form');
            if (el.matches('button,input[type=submit]') && form) form.requestSubmit(el);
            else el.click();
        });
    }, true);
    // Forms that ask before submitting (cancel / reverse / delete) use data-confirm on the form.
    document.addEventListener('submit', e => {
        const form = e.target;
        if (!form.matches('form[data-confirm]') || confirmed.has(form)) { confirmed.delete(form); return; }
        e.preventDefault(); e.stopImmediatePropagation();
        const submitter = e.submitter;
        appConfirm(form.dataset.confirm).then(ok => { if (ok) { confirmed.add(form); form.requestSubmit(submitter || undefined); } });
    }, true);

    /* ---------- Forms: required marks, Enter-to-next, Ctrl+S, busy submit ---------- */
    const fieldsOf = form => $$('input:not([type=hidden]):not([type=checkbox]):not([type=radio]):not([type=button]):not([type=submit]):not([disabled]):not([readonly]),select:not([disabled]),textarea:not([disabled])', form)
        .filter(el => el.getClientRects().length && !el.closest('[hidden],.modal:not(.show)'));
    const markRequired = scope => $$('input[required],select[required],textarea[required],input[data-val-required],select[data-val-required],textarea[data-val-required]', scope).forEach(el => {
        if (!el.id) return;
        // Non-nullable numbers carry an implicit data-val-required; only explicit requirements are marked.
        if (!el.required && (el.matches('[type=number],[inputmode=decimal],[inputmode=numeric],[data-decimal],[data-val-number]') || el.type === 'hidden')) return;
        const label = document.querySelector(`label[for="${CSS.escape(el.id)}"]`);
        if (label) { label.classList.add('is-required'); el.setAttribute('aria-required', 'true'); }
    });
    markRequired(document);
    new MutationObserver(r => { if (r.some(x => x.addedNodes.length)) markRequired(document); }).observe(document.body, { childList: true, subtree: true });

    const isEntryForm = form => form && (form.method || '').toLowerCase() === 'post' && !form.closest('.app-menu-panel,.ledger-auth,[data-menu]') && fieldsOf(form).length >= 3;
    // Enter moves to the next field in data-entry forms (a stray Enter no longer posts a half-filled invoice).
    document.addEventListener('keydown', e => {
        if (e.key !== 'Enter' || e.ctrlKey || e.metaKey || e.altKey || e.isComposing) return;
        const el = e.target;
        if (!el.matches('input,select') || el.matches('[type=submit],[type=button],[type=checkbox],[type=radio],[type=file],[type=search]')) return;
        const form = el.form;
        if (!isEntryForm(form) || form.hasAttribute('data-enter-submit')) return;
        const fields = fieldsOf(form); const i = fields.indexOf(el);
        if (i < 0) return;
        e.preventDefault();
        const next = fields[i + 1];
        if (next) { next.focus(); if (next.select && next.matches('input')) next.select(); }
        else $('button[type=submit].btn-primary,button.btn-primary:not([type=button])', form)?.focus();
    });
    // Ctrl+S saves the document being edited.
    document.addEventListener('keydown', e => {
        if (!(e.ctrlKey || e.metaKey) || e.key.toLowerCase() !== 's') return;
        const forms = $$('main form').filter(isEntryForm);
        const form = document.activeElement?.form && isEntryForm(document.activeElement.form) ? document.activeElement.form : forms.sort((a, b) => fieldsOf(b).length - fieldsOf(a).length)[0];
        if (!form) return;
        e.preventDefault();
        const submit = $('.form-footer button.btn-primary', form) || $('button[type=submit].btn-primary,button.btn-primary:not([type=button])', form) || $('button[type=submit],button:not([type])', form);
        form.requestSubmit(submit || undefined);
    });
    // Busy state after a valid submit (prevents double posting; jQuery validation runs first).
    document.addEventListener('submit', e => {
        const form = e.target;
        if (e.defaultPrevented || (form.method || '').toLowerCase() !== 'post') return;
        if (window.jQuery && jQuery(form).data('validator') && !jQuery(form).valid()) return;
        const btn = e.submitter && e.submitter.matches('.btn') ? e.submitter : null;
        if (btn) setTimeout(() => { btn.setAttribute('aria-busy', 'true'); }, 0);
    });
    window.addEventListener('pageshow', () => $$('.btn[aria-busy=true]').forEach(b => b.removeAttribute('aria-busy')));

    /* ---------- Quick-add party: drawer instead of a modal on top of the invoice ---------- */
    $$('.modal').forEach(m => { if (m.querySelector('[data-inline-party]')) m.classList.add('modal-drawer'); });

    /* ---------- In-area tabs: mark the current one ---------- */
    const here = new URL(location.href);
    const currentPath = here.pathname.replace(/\/index\/?$/i, '').replace(/\/$/, '').toLowerCase() || '/';
    $$('.section-nav').forEach(nav => {
        const links = $$('a', nav);
        let best = null; let bestLen = -1;
        links.forEach(link => {
            const t = new URL(link.href); const p = t.pathname.replace(/\/$/, '').toLowerCase() || '/';
            const pathOk = currentPath === p || currentPath.startsWith(p + '/');
            const queryOk = [...t.searchParams].every(([k, v]) => here.searchParams.get(k) === v);
            const score = p.length + t.searchParams.size * 100;
            if (pathOk && queryOk && score > bestLen) { best = link; bestLen = score; }
        });
        if (best) { best.classList.add('active'); best.setAttribute('aria-current', 'page'); best.scrollIntoView({ block: 'nearest', inline: 'center' }); }
    });

    /* ---------- Tables: client-side sort of the visible page ---------- */
    const cellValue = cell => {
        const text = (cell?.textContent || '').trim();
        const iso = text.match(/^\d{4}-\d{2}-\d{2}/);
        if (iso) return { n: Date.parse(iso[0]), t: text };
        const num = text.replace(/[٠-٩]/g, d => '٠١٢٣٤٥٦٧٨٩'.indexOf(d)).replace(/[,\s٬]|ج\.م|كجم|EGP/g, '').replace('٫', '.');
        const n = /^-?\d+(\.\d+)?$/.test(num) ? parseFloat(num) : NaN;
        return { n, t: text };
    };
    $$('.ledger-page table.table').forEach(table => {
        const tbody = table.tBodies[0]; if (!tbody) return;
        const rows = [...tbody.rows];
        if (rows.length < 2 || rows.some(r => [...r.cells].some(c => c.colSpan > 1))) return;
        $$('thead th', table).forEach((th, col) => {
            const label = th.textContent.trim(); if (!label) return;
            const btn = document.createElement('button');
            btn.type = 'button'; btn.className = 'th-sort'; btn.textContent = label; btn.setAttribute('aria-label', `ترتيب حسب ${label}`);
            th.replaceChildren(btn);
            btn.addEventListener('click', () => {
                const dir = th.getAttribute('aria-sort') === 'ascending' ? 'descending' : 'ascending';
                $$('thead th', table).forEach(h => h.removeAttribute('aria-sort'));
                th.setAttribute('aria-sort', dir);
                const sign = dir === 'ascending' ? 1 : -1;
                const sorted = [...tbody.rows].sort((a, b) => {
                    const x = cellValue(a.cells[col]); const y = cellValue(b.cells[col]);
                    if (!isNaN(x.n) && !isNaN(y.n)) return (x.n - y.n) * sign;
                    return x.t.localeCompare(y.t, 'ar') * sign;
                });
                tbody.append(...sorted);
            });
        });
    });

    /* ---------- Navigation feedback: progress bar + skeleton while the next page loads ---------- */
    const content = $('.ledger-content');
    if (content) {
        const sk = document.createElement('div');
        sk.className = 'app-page-skeleton'; sk.setAttribute('aria-hidden', 'true');
        sk.innerHTML = '<div class="skeleton sk-title"></div><div class="sk-row"><div class="skeleton sk-card"></div><div class="skeleton sk-card"></div><div class="skeleton sk-card"></div><div class="skeleton sk-card"></div></div><div class="skeleton sk-table"></div>';
        content.prepend(sk);
        const bar = document.createElement('div'); bar.className = 'app-progress'; body.append(bar);
        let timer;
        const start = () => { clearTimeout(timer); timer = setTimeout(() => body.classList.add('is-navigating'), 250); };
        document.addEventListener('click', e => {
            const a = e.target.closest('a[href]');
            if (!a || e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || a.target || a.hasAttribute('download')) return;
            const url = new URL(a.href, location.href);
            if (url.origin !== location.origin || url.hash && url.pathname === location.pathname || /\/(Export|Documents)\//i.test(url.pathname)) return;
            start();
        });
        document.addEventListener('submit', e => { if (!e.defaultPrevented && (e.target.method || 'get').toLowerCase() === 'get' && !e.target.closest('[data-menu]')) start(); });
        window.addEventListener('pageshow', () => { clearTimeout(timer); body.classList.remove('is-navigating'); });
    }

    /* ---------- Global Escape ---------- */
    document.addEventListener('keydown', e => {
        if (e.key !== 'Escape') return;
        if (body.classList.contains('drawer-open')) { e.preventDefault(); setDrawer(false, true); }
        closeMenus();
    });
})();
