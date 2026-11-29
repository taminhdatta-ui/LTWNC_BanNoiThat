document.addEventListener('DOMContentLoaded', () => {
    refreshCartBadge();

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
