(() => {
    function animateCountUp(el) {
        const raw = el.getAttribute('data-countup');
        if (raw === null || raw === '') return;

        const target = Number(raw);
        if (!Number.isFinite(target)) return;

        const suffix = el.getAttribute('data-suffix') || '';
        const duration = Number(el.getAttribute('data-duration')) || 900;
        const startTime = performance.now();

        if (target === 0) {
            el.textContent = '0' + suffix;
            return;
        }

        function tick(now) {
            const elapsed = now - startTime;
            const progress = Math.min(elapsed / duration, 1);
            // Ease-out cubic
            const eased = 1 - Math.pow(1 - progress, 3);
            const current = Math.round(target * eased);
            el.textContent = current.toLocaleString('vi-VN') + suffix;

            if (progress < 1) {
                requestAnimationFrame(tick);
            } else {
                el.textContent = Math.round(target).toLocaleString('vi-VN') + suffix;
            }
        }

        requestAnimationFrame(tick);
    }

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-countup]').forEach(animateCountUp);
    });
})();
