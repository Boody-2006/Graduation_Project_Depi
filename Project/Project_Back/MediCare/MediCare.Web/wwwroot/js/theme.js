
// Dark / light mode toggle. The choice is saved in the browser.
(function () {
    var btn = document.getElementById('themeToggle');
    var icon = document.getElementById('themeToggleIcon');

    if (!btn || !icon) return;

    function show(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);

        icon.className = theme === 'dark'
            ? 'bi bi-sun-fill'
            : 'bi bi-moon-stars-fill';

        btn.setAttribute(
            'aria-pressed',
            theme === 'dark' ? 'true' : 'false'
        );
    }

    show(document.documentElement.getAttribute('data-bs-theme') || 'light');

    btn.addEventListener('click', function () {
        var currentTheme = document.documentElement.getAttribute('data-bs-theme');
        var next = currentTheme === 'dark' ? 'light' : 'dark';

        show(next);

        try {
            localStorage.setItem('theme', next);
        } catch (e) { }
    });
})();
