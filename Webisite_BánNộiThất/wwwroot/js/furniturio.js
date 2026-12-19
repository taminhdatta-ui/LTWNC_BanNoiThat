document.addEventListener('DOMContentLoaded', () => {
    refreshCartBadge();
    initProductGallery();
    initProduct3DViewer();
    initRecommendationWidgets();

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
                if (data.redirectUrl) {
                    await refreshCartBadge();
                    setTimeout(() => {
                        window.location.href = data.redirectUrl;
                    }, 500);
                }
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

function escapeHtmlRec(str) {
    return String(str ?? '')
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

function sanitizeImgUrlRec(url) {
    const fallback = '/images/products/placeholder.svg';
    if (!url || typeof url !== 'string') return fallback;
    const trimmed = url.trim();
    if (trimmed.startsWith('/') && !trimmed.startsWith('//')) return trimmed;
    if (/^https?:\/\//i.test(trimmed)) return trimmed;
    return fallback;
}

function formatVndRec(value) {
    const num = Number(value);
    if (!Number.isFinite(num)) return '0đ';
    return `${Math.round(num).toLocaleString('en-US')}đ`;
}

function renderStarsHtmlRec(avg) {
    const score = Number.isFinite(Number(avg)) ? Number(avg) : 0;
    let html = `<span class="d-inline-flex align-items-center gap-1 fn-rec-stars" style="color:#d7b72c;" aria-label="${score.toFixed(1)} trên 5 sao">`;
    for (let i = 1; i <= 5; i++) {
        if (score >= i - 0.25) html += '<i class="bi bi-star-fill"></i>';
        else if (score >= i - 0.75) html += '<i class="bi bi-star-half"></i>';
        else html += '<i class="bi bi-star text-secondary opacity-25"></i>';
    }
    html += '</span>';
    return html;
}

function renderSkeletonCardsRec(count, colClass) {
    let html = '';
    for (let i = 0; i < count; i++) {
        html += `
        <div class="${colClass}">
            <div class="fn-product-card fn-rec-skeleton" aria-hidden="true">
                <div class="fn-rec-skel-thumb"></div>
                <div class="p-3 d-flex flex-column gap-2">
                    <div class="fn-rec-skel-line" style="width:45%;height:11px;"></div>
                    <div class="fn-rec-skel-line" style="width:85%;height:16px;"></div>
                    <div class="fn-rec-skel-line" style="width:65%;height:12px;"></div>
                    <div class="fn-rec-skel-line mt-2" style="width:55%;height:18px;"></div>
                </div>
            </div>
        </div>`;
    }
    return html;
}

function renderProductCardRec(item, colClass, showMatchBadge) {
    const id = parseInt(item.maSanPham, 10) || 0;
    const detailUrl = `/Products/Detail/${id}`;
    const imgUrl = escapeHtmlRec(sanitizeImgUrlRec(item.anhChinh));
    const name = escapeHtmlRec(item.tenSanPham);
    const cat = escapeHtmlRec(item.tenDanhMuc || 'Nội thất');
    const mat = escapeHtmlRec(item.chatLieu || 'Gỗ tự nhiên');
    const dim = item.kichThuoc ? ` · ${escapeHtmlRec(item.kichThuoc)}` : '';
    const discount = Number(item.phanTramGiam || 0);
    const finalPrice = formatVndRec(item.giaBanCuoi);
    const origPrice = formatVndRec(item.giaBan);
    const avgStar = Number(item.saoTrungBinh || 0);
    const reviewCount = parseInt(item.soDanhGia, 10) || 0;
    const stock = parseInt(item.tongKhaDung, 10) || 0;
    const matchPct = parseInt(item.doTuongDongPhanTram, 10) || 0;
    const reason = item.lyDoGoiY ? escapeHtmlRec(item.lyDoGoiY) : '';

    const saleTag = discount > 0
        ? `<span class="fn-sale-tag">-${Math.round(discount)}%</span>`
        : '';
    const matchTag = showMatchBadge && matchPct > 0
        ? `<span class="fn-rec-match-tag" title="Độ tương đồng theo mô hình Content-Based ML">${matchPct}% phù hợp</span>`
        : '';
    const strikePrice = discount > 0
        ? `<span class="small text-muted text-decoration-line-through">${origPrice}</span>`
        : '';
    const reasonHtml = reason
        ? `<div class="fn-rec-reason" title="${reason}"><i class="bi bi-stars me-1"></i>${reason}</div>`
        : '';
    const ratingText = reviewCount > 0 ? `${avgStar.toFixed(1)} (${reviewCount})` : '(0)';
    const disabledAttr = stock <= 0 ? 'disabled' : '';
    const cartTitle = stock > 0 ? 'Thêm vào giỏ' : 'Tạm hết hàng';

    return `
    <div class="${colClass}">
        <div class="fn-product-card">
            <a href="${detailUrl}" class="fn-product-thumb">
                <img src="${imgUrl}" alt="${name}" loading="lazy" decoding="async"
                     onerror="this.onerror=null;this.src='/images/products/placeholder.svg';" />
                ${saleTag}
                ${matchTag}
            </a>
            <div class="p-3 d-flex flex-column flex-grow-1">
                <div class="small text-muted mb-1 text-truncate">${cat}</div>
                <a href="${detailUrl}" class="fw-bold fs-6 mb-1 text-dark fn-rec-title">${name}</a>
                <div class="small text-muted text-truncate mb-2">${mat}${dim}</div>
                ${reasonHtml}
                <div class="mt-auto">
                    <div class="d-flex align-items-baseline flex-wrap gap-2 mb-2">
                        <span class="fw-bold fs-5 fn-rec-price" style="color:var(--f-emerald-800)">${finalPrice}</span>
                        ${strikePrice}
                    </div>
                    <div class="d-flex justify-content-between align-items-center gap-1">
                        <span class="small d-inline-flex align-items-center gap-1 text-nowrap">
                            ${renderStarsHtmlRec(avgStar)}
                            <span class="text-muted" style="font-size:12px;">${ratingText}</span>
                        </span>
                        <button type="button" onclick="addToCartAjax(${id})"
                                class="btn btn-sm fn-btn-emerald rounded-3 px-2 py-1"
                                title="${cartTitle}" ${disabledAttr}>
                            <i class="bi bi-cart-plus"></i>
                        </button>
                    </div>
                </div>
            </div>
        </div>
    </div>`;
}

function getStrategyBadgeMetaRec(strategy) {
    switch (strategy) {
        case 'Hybrid':
            return { icon: 'bi-cpu', text: 'Hybrid ML' };
        case 'ContentBased':
            return { icon: 'bi-diagram-3', text: 'Content-Based ML' };
        case 'PopularityFallback':
            return { icon: 'bi-fire', text: 'Phổ biến · Khách mới' };
        case 'Popularity':
            return { icon: 'bi-fire', text: 'Phổ biến nhất' };
        default:
            return null;
    }
}

function initRecommendationWidgets() {
    const widgets = document.querySelectorAll('[data-rec-widget]');
    if (!widgets.length) return;

    widgets.forEach(section => {
        const mode = section.dataset.recWidget;
        const colClass = section.dataset.recColClass || 'col-6 col-md-4 col-lg-3';
        const limit = parseInt(section.dataset.recLimit || '4', 10) || 4;
        const showMatch = section.dataset.recShowMatch === 'true';
        const isCustomer = section.dataset.recIsCustomer === 'true';

        const gridEl = section.querySelector('[data-rec-grid]');
        const emptyEl = section.querySelector('[data-rec-empty]');
        const emptyTitleEl = section.querySelector('[data-rec-empty-title]');
        const emptyTextEl = section.querySelector('[data-rec-empty-text]');
        const badgeEl = section.querySelector('[data-rec-strategy-badge]');
        const subtitleEl = section.querySelector('[data-rec-subtitle]');
        const headingEl = section.querySelector('[data-rec-heading]');
        const prefsEl = section.querySelector('[data-rec-prefs]');
        const tabs = Array.from(section.querySelectorAll('[data-rec-tab]'));
        const loadPopBtn = section.querySelector('[data-rec-load-popular]');

        if (!gridEl) return;

        let activeEndpoint = section.dataset.recEndpoint;

        async function loadRecommendations(url, options = {}) {
            if (!url) return;
            activeEndpoint = url;
            const isPopularTab = options.isPopularTab === true;

            gridEl.hidden = false;
            gridEl.setAttribute('aria-busy', 'true');
            gridEl.innerHTML = renderSkeletonCardsRec(limit, colClass);
            if (emptyEl) emptyEl.hidden = true;

            try {
                const res = await fetch(url, {
                    method: 'GET',
                    headers: { 'Accept': 'application/json' },
                    credentials: 'same-origin'
                });

                // Nếu phiên hết hạn ở Trang chủ thì tự hạ cấp sang sản phẩm phổ biến công khai
                if ((res.status === 401 || res.status === 403) && mode === 'home' && section.dataset.recPopularEndpoint && !options.isFallbackRetry) {
                    return loadRecommendations(section.dataset.recPopularEndpoint, { isFallbackRetry: true, isPopularTab: true });
                }

                if (!res.ok) {
                    throw new Error(`HTTP ${res.status}`);
                }

                const payload = await res.json();
                const data = payload?.data;
                if (!payload?.success || !data) {
                    throw new Error(payload?.message || 'Dữ liệu gợi ý không hợp lệ.');
                }

                // Cập nhật badge thuật toán
                if (badgeEl) {
                    const meta = getStrategyBadgeMetaRec(data.strategy);
                    if (meta) {
                        badgeEl.innerHTML = `<i class="bi ${meta.icon}"></i>${escapeHtmlRec(meta.text)}`;
                        badgeEl.hidden = false;
                    } else {
                        badgeEl.hidden = true;
                    }
                }

                // Cập nhật mô tả & danh mục ưa thích (chỉ dùng số liệu ẩn danh, không PII)
                if (prefsEl) {
                    const cats = Array.isArray(data.preferredCategories) ? data.preferredCategories : [];
                    if (cats.length > 0 && data.isPersonalized && !isPopularTab) {
                        const pills = cats.map(c => `<span class="fn-rec-pref-pill">${escapeHtmlRec(c)}</span>`).join('');
                        prefsEl.innerHTML = `<span class="small text-muted me-1 align-self-center">Quan tâm:</span>${pills}`;
                        prefsEl.hidden = false;
                    } else {
                        prefsEl.innerHTML = '';
                        prefsEl.hidden = true;
                    }
                }

                if (subtitleEl) {
                    const summary = data.userInteractionSummary;
                    if (mode === 'home') {
                        if (isPopularTab && isCustomer) {
                            if (headingEl) headingEl.textContent = 'Sản phẩm phổ biến nhất';
                            subtitleEl.textContent = 'Xếp hạng theo số lượt mua thực tế, số đánh giá và điểm sao trung bình Bayesian.';
                        } else if (data.isPersonalized && summary) {
                            if (headingEl) headingEl.textContent = 'Sản phẩm dành cho bạn';
                            subtitleEl.textContent = `Cá nhân hóa từ ${summary.validOrderCount} đơn hàng và ${summary.reviewCount} lượt đánh giá của bạn.`;
                        } else if (isCustomer) {
                            if (headingEl) headingEl.textContent = 'Sản phẩm dành cho bạn';
                            subtitleEl.textContent = data.notice || 'Bạn chưa có lịch sử mua hàng hoặc đánh giá. Đang hiển thị các sản phẩm phổ biến nhất.';
                        } else {
                            if (headingEl) headingEl.textContent = 'Sản phẩm dành cho bạn';
                            subtitleEl.innerHTML = 'Gợi ý phổ biến theo lượt mua &amp; đánh giá thực tế · <a href="/Account/Login" class="fw-semibold text-decoration-underline" style="color:var(--f-emerald-800)">Đăng nhập</a> để cá nhân hóa.';
                        }
                    } else if (mode === 'profile') {
                        if (isPopularTab) {
                            if (headingEl) headingEl.textContent = 'Sản phẩm phổ biến gợi ý';
                            subtitleEl.textContent = 'Xếp hạng theo lượt mua và đánh giá thực tế từ khách hàng Furniturio.';
                        } else if (data.isPersonalized && summary) {
                            if (headingEl) headingEl.textContent = 'Gợi ý dựa trên lịch sử mua hàng';
                            subtitleEl.textContent = `Phân tích từ ${summary.validOrderCount} đơn hàng (${summary.purchasedProductCount} sản phẩm) và ${summary.reviewCount} đánh giá của bạn.`;
                        } else {
                            subtitleEl.textContent = 'Hãy mua sắm hoặc đánh giá sản phẩm để hệ thống ML học sở thích của bạn.';
                        }
                    }
                }

                const items = Array.isArray(data.items) ? data.items : [];
                if (items.length === 0) {
                    gridEl.innerHTML = '';
                    gridEl.hidden = true;
                    gridEl.setAttribute('aria-busy', 'false');
                    if (emptyEl) {
                        if (emptyTitleEl) {
                            emptyTitleEl.textContent = mode === 'similar'
                                ? 'Không tìm thấy sản phẩm tương tự'
                                : (data.isPersonalized ? 'Bạn đã trải nghiệm toàn bộ danh mục' : 'Chưa có sản phẩm gợi ý phù hợp');
                        }
                        if (emptyTextEl) {
                            emptyTextEl.textContent = data.notice || payload.message || 'Hiện chưa có sản phẩm phù hợp để hiển thị.';
                        }
                        if (loadPopBtn) {
                            loadPopBtn.hidden = isPopularTab || data.isPersonalized;
                        }
                        emptyEl.hidden = false;
                    }
                    return;
                }

                gridEl.innerHTML = items.map(item => renderProductCardRec(item, colClass, showMatch && !isPopularTab)).join('');
                gridEl.setAttribute('aria-busy', 'false');
                if (emptyEl) emptyEl.hidden = true;
            } catch {
                gridEl.innerHTML = '';
                gridEl.hidden = true;
                gridEl.setAttribute('aria-busy', 'false');
                if (badgeEl) badgeEl.hidden = true;
                if (emptyEl) {
                    if (emptyTitleEl) emptyTitleEl.textContent = 'Tạm thời chưa thể tải gợi ý';
                    if (emptyTextEl) emptyTextEl.textContent = 'Hệ thống gợi ý đang tạm gián đoạn. Các chức năng mua sắm khác vẫn hoạt động bình thường.';
                    const actions = emptyEl.querySelector('[data-rec-empty-actions]');
                    if (actions && !actions.querySelector('[data-rec-retry]')) {
                        const btn = document.createElement('button');
                        btn.type = 'button';
                        btn.className = 'btn btn-sm btn-outline-secondary rounded-3';
                        btn.setAttribute('data-rec-retry', '1');
                        btn.innerHTML = '<i class="bi bi-arrow-clockwise me-1"></i>Thử lại';
                        btn.addEventListener('click', () => loadRecommendations(activeEndpoint, options));
                        actions.prepend(btn);
                    }
                    emptyEl.hidden = false;
                }
            }
        }

        // Gắn sự kiện chuyển tab trên Trang chủ (Dành cho bạn / Phổ biến)
        tabs.forEach(tab => {
            tab.addEventListener('click', () => {
                const target = tab.dataset.recTab;
                tabs.forEach(t => {
                    const active = t === tab;
                    t.classList.toggle('active', active);
                    t.setAttribute('aria-selected', active ? 'true' : 'false');
                });
                if (target === 'popular') {
                    loadRecommendations(section.dataset.recPopularEndpoint, { isPopularTab: true });
                } else {
                    loadRecommendations(section.dataset.recForyouEndpoint, { isPopularTab: false });
                }
            });
        });

        // Nút xem sản phẩm phổ biến khi khách hàng mới chưa có lịch sử trên Trang cá nhân
        loadPopBtn?.addEventListener('click', () => {
            if (section.dataset.recPopularEndpoint) {
                loadRecommendations(section.dataset.recPopularEndpoint, { isPopularTab: true });
            }
        });

        loadRecommendations(activeEndpoint, { isPopularTab: mode === 'home' && !isCustomer });
    });
}
