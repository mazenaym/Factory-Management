(() => {
    const sidebar = document.getElementById('main-nav');
    const toggle = document.querySelector('.nav-toggle');
    const overlay = document.querySelector('.drawer-overlay');
    const mobile = matchMedia('(max-width: 760px)');
    function setOpen(open, restoreFocus = false) {
        document.body.classList.toggle('drawer-open', open);
        toggle?.setAttribute('aria-expanded', String(open));
        if (overlay) overlay.hidden = !open;
        if (sidebar) sidebar.inert = mobile.matches && !open;
        if (open) sidebar?.querySelector('.drawer-close')?.focus();
        else if (restoreFocus) toggle?.focus();
    }
    toggle?.addEventListener('click', () => setOpen(!document.body.classList.contains('drawer-open')));
    document.querySelector('.drawer-close')?.addEventListener('click', () => setOpen(false, true));
    overlay?.addEventListener('click', () => setOpen(false, true));
    document.addEventListener('keydown', event => {
        if (!document.body.classList.contains('drawer-open')) return;
        if (event.key === 'Escape') setOpen(false, true);
        if (event.key === 'Tab') {
            const items = [...sidebar.querySelectorAll('a,button')].filter(x => x.getClientRects().length);
            const first = items[0], last = items.at(-1);
            if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
            else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
        }
    });
    mobile.addEventListener('change', () => setOpen(false));
    setOpen(false);
    document.querySelectorAll('.section-nav a').forEach(link => {
        const target = new URL(link.href);
        const currentPath = location.pathname.replace(/\/index\/?$/i, '').replace(/\/$/, '').toLowerCase();
        const targetPath = target.pathname.toLowerCase();
        const active = (currentPath === targetPath || currentPath.startsWith(targetPath + '/'))
            && (!target.search || target.searchParams.get('tab') === new URL(location.href).searchParams.get('tab'))
            && !(target.pathname === '/Accounts' && !target.search && new URL(location.href).searchParams.get('tab') === 'suppliers');
        if (active) { link.classList.add('active'); link.setAttribute('aria-current', 'page'); }
    });
})();
