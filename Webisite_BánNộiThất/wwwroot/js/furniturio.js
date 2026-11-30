document.addEventListener('DOMContentLoaded', () => {
    refreshCartBadge();
    initProductGallery();
    initProduct3DViewer();

    // Password eye toggle
    document.querySelectorAll('[data-toggle-password]').forEach(btn => {
        btn.addEventListener('click', () => {
            const input = document.querySelector(btn.getAttribute('data-toggle-password'));
            if (!input) return;
            const isPwd = input.type === 'password';
            input.type = isPwd ? 'text' : 'password';
            btn.innerHTML = isPwd ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>';
        });
    });

    // Hero hotspots switcher
    document.querySelectorAll('.fn-hero-hotspot').forEach(dot => {
        dot.addEventListener('click', () => {
            document.querySelectorAll('.fn-hero-hotspot').forEach(d => d.classList.remove('active'));
            dot.classList.add('active');
            const card = document.getElementById('hero-glass-card');
            if (!card) return;
            card.querySelector('[data-hc-name]').textContent = dot.dataset.name;
            card.querySelector('[data-hc-desc]').textContent = dot.dataset.desc;
            card.querySelector('[data-hc-price]').textContent = dot.dataset.price;
            card.querySelector('[data-hc-link]').href = dot.dataset.url;
        });
    });

    // Chatbot toggle & submit
    const chatFab = document.getElementById('fn-chat-fab');
    const chatBox = document.getElementById('fn-chat-box');
    const chatForm = document.getElementById('fn-chat-form');
    const chatInput = document.getElementById('fn-chat-input');
    const chatMessages = document.getElementById('fn-chat-messages');

    if (chatFab && chatBox) {
        chatFab.addEventListener('click', () => chatBox.classList.toggle('open'));
        document.getElementById('fn-chat-close')?.addEventListener('click', () => chatBox.classList.remove('open'));
    }

    if (chatForm && chatInput && chatMessages) {
        chatForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const text = chatInput.value.trim();
            if (!text) return;
            appendMsg(text, 'user');
            chatInput.value = '';
            try {
                const res = await fetch('/Chatbot/Ask', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ message: text })
                });
                const data = await res.json();
                appendMsg(data.reply, 'bot');
            } catch {
                appendMsg('Xin lỗi, kết nối tạm gián đoạn. Vui lòng thử lại.', 'bot');
            }
        });
    }

    function appendMsg(html, role) {
        const div = document.createElement('div');
        div.className = `fn-chat-msg ${role}`;
        div.innerHTML = html;
        chatMessages.appendChild(div);
        chatMessages.scrollTop = chatMessages.scrollHeight;
    }
});

async function refreshCartBadge() {
    const badge = document.getElementById('fn-cart-count');
    if (!badge) return;
    try {
        const res = await fetch('/Cart/Count');
        const data = await res.json();
        badge.textContent = data.count ?? 0;
        badge.style.display = (data.count ?? 0) > 0 ? 'inline-flex' : 'none';
    } catch { }
}

async function addToCartAjax(productId, qtyInputSelector) {
    const qtyEl = qtyInputSelector ? document.querySelector(qtyInputSelector) : null;
    const quantity = qtyEl ? parseInt(qtyEl.value || '1', 10) : 1;
    const formData = new FormData();
    formData.append('productId', productId);
    formData.append('quantity', isNaN(quantity) ? 1 : quantity);

    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    const res = await fetch('/Cart/Add', {
        method: 'POST',
        headers: {
            'X-Requested-With': 'XMLHttpRequest',
            ...(token ? { 'RequestVerificationToken': token } : {})
        },
        body: formData
    });
    const data = await res.json();
    if (data.ok) {
        await refreshCartBadge();
        showToast(data.message || 'Đã thêm vào giỏ hàng');
    } else {
        showToast(data.message || 'Không thể thêm vào giỏ hàng', true);
    }
}

async function toggleWishlistAjax(productId, btn) {
    const formData = new FormData();
    formData.append('productId', productId);
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
    const res = await fetch('/Products/ToggleWishlist', {
        method: 'POST',
        headers: token ? { 'RequestVerificationToken': token } : {},
        body: formData
    });
    const data = await res.json();
    if (data.ok && btn) {
        btn.innerHTML = data.added
            ? '<i class="bi bi-heart-fill text-danger"></i>'
            : '<i class="bi bi-heart"></i>';
        showToast(data.added ? 'Đã thêm vào danh sách yêu thích' : 'Đã bỏ khỏi yêu thích');
    }
}

function showToast(msg, isError = false) {
    const existing = document.getElementById('fn-toast');
    if (existing) existing.remove();
    const t = document.createElement('div');
    t.id = 'fn-toast';
    t.style.cssText = `position:fixed;top:88px;right:24px;z-index:1200;padding:12px 18px;border-radius:12px;font-size:14px;font-weight:600;color:#fff;background:${isError ? '#b91c1c' : '#006436'};box-shadow:0 12px 30px rgba(0,0,0,0.18);`;
    t.textContent = msg;
    document.body.appendChild(t);
    setTimeout(() => t.remove(), 3200);
}

function initProductGallery() {
    const gallery = document.getElementById('pd-gallery');
    const stage = document.getElementById('pd-gallery-stage');
    const mainImg = document.getElementById('pd-main-img');
    if (!gallery || !stage || !mainImg) return;

    let images = [];
    try {
        images = JSON.parse(gallery.dataset.galleryImages || '[]');
    } catch { }
    if (!Array.isArray(images) || images.length === 0) {
        images = [mainImg.getAttribute('src') || '/images/products/placeholder.svg'];
    }

    let currentIndex = 0;
    const thumbs = Array.from(document.querySelectorAll('#pd-gallery-thumbs .fn-gallery-thumb'));
    const counter = document.getElementById('pd-gallery-counter');
    const prevBtn = document.getElementById('pd-gallery-prev');
    const nextBtn = document.getElementById('pd-gallery-next');
    const fsBtn = document.getElementById('pd-gallery-fullscreen');

    const lightbox = document.getElementById('fn-lightbox');
    const lbImg = document.getElementById('fn-lb-img');
    const lbBody = document.getElementById('fn-lb-body');
    const lbCounter = document.getElementById('fn-lb-counter');
    const lbPrev = document.getElementById('fn-lb-prev');
    const lbNext = document.getElementById('fn-lb-next');
    const lbClose = document.getElementById('fn-lb-close');
    const lbZoom = document.getElementById('fn-lb-zoom');
    const lbThumbs = Array.from(document.querySelectorAll('#fn-lb-thumbs .fn-lb-thumb'));

    [mainImg, lbImg].forEach(imgEl => {
        imgEl?.addEventListener('error', () => {
            if (!imgEl.getAttribute('src')?.endsWith('/images/products/placeholder.svg')) {
                imgEl.src = '/images/products/placeholder.svg';
            }
        });
    });

    function setActive(index) {
        if (images.length === 0) return;
        currentIndex = ((index % images.length) + images.length) % images.length;
        const src = images[currentIndex];

        if (mainImg.getAttribute('src') !== src) {
            mainImg.classList.add('is-switching');
            mainImg.src = src;
            setTimeout(() => mainImg.classList.remove('is-switching'), 180);
        }

        thumbs.forEach((btn, i) => btn.classList.toggle('active', i === currentIndex));
        if (counter) counter.textContent = `${currentIndex + 1} / ${images.length}`;

        if (lbImg) {
            lbImg.src = src;
            setLightboxZoom(false);
        }
        if (lbCounter) lbCounter.textContent = `${currentIndex + 1} / ${images.length}`;
        lbThumbs.forEach((btn, i) => btn.classList.toggle('active', i === currentIndex));
    }

    function setLightboxZoom(zoomed) {
        if (!lbImg || !lbZoom) return;
        lbImg.classList.toggle('is-zoomed', zoomed);
        lbZoom.innerHTML = zoomed ? '<i class="bi bi-zoom-out"></i>' : '<i class="bi bi-zoom-in"></i>';
    }

    function openLightbox() {
        if (!lightbox) return;
        setActive(currentIndex);
        lightbox.hidden = false;
        document.body.style.overflow = 'hidden';
    }

    function closeLightbox() {
        if (!lightbox || lightbox.hidden) return;
        lightbox.hidden = true;
        setLightboxZoom(false);
        document.body.style.overflow = '';
    }

    thumbs.forEach(btn => {
        btn.addEventListener('click', () => {
            const idx = parseInt(btn.dataset.galleryIndex || '0', 10);
            if (!isNaN(idx)) setActive(idx);
        });
    });

    prevBtn?.addEventListener('click', (e) => { e.stopPropagation(); setActive(currentIndex - 1); });
    nextBtn?.addEventListener('click', (e) => { e.stopPropagation(); setActive(currentIndex + 1); });
    fsBtn?.addEventListener('click', (e) => { e.stopPropagation(); openLightbox(); });

    stage.addEventListener('click', (e) => {
        if (e.target.closest('button')) return;
        openLightbox();
    });

    // Hover zoom & pan on pointer devices
    if (window.matchMedia('(hover: hover)').matches) {
        stage.addEventListener('mousemove', (e) => {
            if (e.target.closest('button')) {
                stage.classList.remove('is-zooming');
                return;
            }
            const rect = stage.getBoundingClientRect();
            const x = ((e.clientX - rect.left) / rect.width) * 100;
            const y = ((e.clientY - rect.top) / rect.height) * 100;
            mainImg.style.transformOrigin = `${x.toFixed(1)}% ${y.toFixed(1)}%`;
            stage.classList.add('is-zooming');
        });
        stage.addEventListener('mouseleave', () => {
            stage.classList.remove('is-zooming');
            mainImg.style.transformOrigin = 'center center';
        });
    }

    // Touch swipe helper for main stage & lightbox
    function bindSwipe(el) {
        if (!el) return;
        let startX = 0;
        let startY = 0;
        el.addEventListener('touchstart', (e) => {
            if (e.touches.length !== 1) return;
            startX = e.touches[0].clientX;
            startY = e.touches[0].clientY;
        }, { passive: true });
        el.addEventListener('touchend', (e) => {
            if (images.length <= 1 || e.changedTouches.length !== 1) return;
            const dx = e.changedTouches[0].clientX - startX;
            const dy = e.changedTouches[0].clientY - startY;
            if (Math.abs(dx) > 40 && Math.abs(dx) > Math.abs(dy)) {
                setActive(dx < 0 ? currentIndex + 1 : currentIndex - 1);
            }
        }, { passive: true });
    }
    bindSwipe(stage);
    bindSwipe(lbBody);

    lbPrev?.addEventListener('click', (e) => { e.stopPropagation(); setActive(currentIndex - 1); });
    lbNext?.addEventListener('click', (e) => { e.stopPropagation(); setActive(currentIndex + 1); });
    lbClose?.addEventListener('click', closeLightbox);
    lbZoom?.addEventListener('click', () => setLightboxZoom(!lbImg?.classList.contains('is-zoomed')));
    lbImg?.addEventListener('click', (e) => {
        e.stopPropagation();
        setLightboxZoom(!lbImg.classList.contains('is-zoomed'));
    });
    lbBody?.addEventListener('click', (e) => {
        if (e.target === lbBody) closeLightbox();
    });
    lbThumbs.forEach(btn => {
        btn.addEventListener('click', () => {
            const idx = parseInt(btn.dataset.lbIndex || '0', 10);
            if (!isNaN(idx)) setActive(idx);
        });
    });

    document.addEventListener('keydown', (e) => {
        if (!lightbox || lightbox.hidden) return;
        if (e.key === 'Escape') closeLightbox();
        else if (e.key === 'ArrowLeft' && images.length > 1) setActive(currentIndex - 1);
        else if (e.key === 'ArrowRight' && images.length > 1) setActive(currentIndex + 1);
    });
}

let modelViewerScriptPromise = null;
function loadModelViewerScript() {
    if (customElements.get('model-viewer')) return Promise.resolve();
    if (modelViewerScriptPromise) return modelViewerScriptPromise;

    modelViewerScriptPromise = new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.type = 'module';
        script.src = 'https://ajax.googleapis.com/ajax/libs/model-viewer/3.5.0/model-viewer.min.js';
        script.onload = () => customElements.whenDefined('model-viewer').then(resolve, reject);
        script.onerror = () => {
            modelViewerScriptPromise = null;
            reject(new Error('Không thể tải thư viện 3D'));
        };
        document.head.appendChild(script);
    });
    return modelViewerScriptPromise;
}

function initProduct3DViewer() {
    const tabsWrap = document.getElementById('pd-media-tabs');
    const view2D = document.getElementById('pd-view-2d');
    const view3D = document.getElementById('pd-view-3d');
    const viewer = document.getElementById('pd-model-viewer');
    if (!tabsWrap || !view2D || !view3D || !viewer) return;

    const loadingEl = document.getElementById('pd-3d-loading');
    const errorEl = document.getElementById('pd-3d-error');
    const zoomInBtn = document.getElementById('pd-3d-zoom-in');
    const zoomOutBtn = document.getElementById('pd-3d-zoom-out');
    const autoRotBtn = document.getElementById('pd-3d-autorotate');
    const resetBtn = document.getElementById('pd-3d-reset');
    const fallback2DBtn = document.getElementById('pd-3d-fallback-2d');
    const tabs = Array.from(tabsWrap.querySelectorAll('[data-media-mode]'));

    const DEFAULT_ORBIT = '35deg 72deg 105%';
    let modelActivated = false;
    let modelLoaded = false;

    function showError() {
        if (loadingEl) loadingEl.hidden = true;
        if (errorEl) errorEl.hidden = false;
    }

    viewer.addEventListener('load', () => {
        modelLoaded = true;
        if (loadingEl) loadingEl.hidden = true;
        if (errorEl) errorEl.hidden = true;
    });

    viewer.addEventListener('error', () => {
        showError();
    });

    async function activate3D() {
        if (modelActivated) {
            if (!modelLoaded && errorEl?.hidden && loadingEl) loadingEl.hidden = false;
            return;
        }
        modelActivated = true;
        if (errorEl) errorEl.hidden = true;
        if (loadingEl) loadingEl.hidden = false;

        try {
            await loadModelViewerScript();
            const src = viewer.dataset.modelSrc;
            if (!src) {
                showError();
                return;
            }
            viewer.setAttribute('src', src);
        } catch {
            showError();
        }
    }

    function switchMode(mode) {
        const is3D = mode === '3d';
        view2D.hidden = is3D;
        view3D.hidden = !is3D;
        tabs.forEach(btn => {
            const active = btn.dataset.mediaMode === mode;
            btn.classList.toggle('active', active);
            btn.setAttribute('aria-selected', active ? 'true' : 'false');
        });
        if (is3D) activate3D();
    }

    tabs.forEach(btn => {
        btn.addEventListener('click', () => switchMode(btn.dataset.mediaMode));
    });

    fallback2DBtn?.addEventListener('click', () => switchMode('2d'));

    zoomInBtn?.addEventListener('click', () => {
        if (typeof viewer.zoom === 'function') viewer.zoom(2);
    });
    zoomOutBtn?.addEventListener('click', () => {
        if (typeof viewer.zoom === 'function') viewer.zoom(-2);
    });
    autoRotBtn?.addEventListener('click', () => {
        const next = !viewer.hasAttribute('auto-rotate');
        if (next) viewer.setAttribute('auto-rotate', '');
        else viewer.removeAttribute('auto-rotate');
        autoRotBtn.classList.toggle('active', next);
        autoRotBtn.setAttribute('aria-pressed', next ? 'true' : 'false');
    });
    resetBtn?.addEventListener('click', () => {
        viewer.removeAttribute('auto-rotate');
        autoRotBtn?.classList.remove('active');
        autoRotBtn?.setAttribute('aria-pressed', 'false');
        viewer.cameraOrbit = DEFAULT_ORBIT;
        viewer.fieldOfView = 'auto';
        if (typeof viewer.jumpCameraToGoal === 'function') viewer.jumpCameraToGoal();
    });
}
