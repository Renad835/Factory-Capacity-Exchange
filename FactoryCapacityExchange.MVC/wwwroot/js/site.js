(() => {
    const navToggle = document.querySelector('.site-nav-toggle');
    const nav = document.querySelector('#site-navigation');
    if (navToggle && nav) {
        navToggle.addEventListener('click', () => {
            const isOpen = navToggle.getAttribute('aria-expanded') === 'true';
            navToggle.setAttribute('aria-expanded', String(!isOpen));
            navToggle.setAttribute('aria-label', !isOpen ? 'Close navigation' : 'Open navigation');
            nav.classList.toggle('is-open', !isOpen);
        });
        nav.querySelectorAll('a, button').forEach(item => item.addEventListener('click', () => {
            navToggle.setAttribute('aria-expanded', 'false');
            navToggle.setAttribute('aria-label', 'Open navigation');
            nav.classList.remove('is-open');
        }));
    }

    document.querySelectorAll('[data-password-toggle]').forEach(button => {
        button.addEventListener('click', () => {
            const input = button.parentElement?.querySelector('input');
            if (!input) return;
            const showing = input.type === 'text';
            input.type = showing ? 'password' : 'text';
            button.textContent = showing ? 'Show' : 'Hide';
            button.setAttribute('aria-label', showing ? 'Show password' : 'Hide password');
        });
    });

    document.querySelectorAll('form[data-loading-form]').forEach(form => {
        form.addEventListener('submit', event => {
            if (typeof form.checkValidity === 'function' && !form.checkValidity()) return;
            if (window.jQuery?.fn?.valid && !window.jQuery(form).valid()) return;
            const button = form.querySelector('[data-loading-button]');
            if (!button) return;
            button.disabled = true;
            button.setAttribute('aria-busy', 'true');
            const label = button.getAttribute('data-loading-label');
            if (label) button.textContent = label;
        });
    });

    document.addEventListener('click', event => {
        document.querySelectorAll('.site-user-menu[open]').forEach(menu => {
            if (!menu.contains(event.target)) menu.removeAttribute('open');
        });
    });

    const revealItems = document.querySelectorAll('[data-reveal]');
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (revealItems.length && !reduceMotion && 'IntersectionObserver' in window) {
        document.body.classList.add('reveal-enabled');
        const observer = new IntersectionObserver((entries, currentObserver) => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                entry.target.classList.add('is-visible');
                currentObserver.unobserve(entry.target);
            });
        }, { threshold: 0.14, rootMargin: '0px 0px -30px 0px' });
        revealItems.forEach(item => observer.observe(item));
        window.addEventListener('pagehide', () => observer.disconnect(), { once: true });
    } else {
        revealItems.forEach(item => item.classList.add('is-visible'));
    }

    document.addEventListener('keydown', event => {
        if (event.key !== 'Escape') return;
        const navToggle = document.querySelector('.site-nav-toggle');
        const nav = document.querySelector('#site-navigation');
        if (navToggle && nav) {
            navToggle.setAttribute('aria-expanded', 'false');
            navToggle.setAttribute('aria-label', 'Open navigation');
            nav.classList.remove('is-open');
            navToggle.focus();
        }
        document.querySelectorAll('.site-user-menu[open]').forEach(menu => menu.removeAttribute('open'));
    });
})();