window.DeliveryApp = (function () {
    const BASE_API = "/api/delivery";

    function escapeHtml(value) {
        return String(value ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function formatVnd(amount) {
        return new Intl.NumberFormat("vi-VN").format(Number(amount || 0)) + " ₫";
    }

    function formatDateTime(iso) {
        if (!iso) return "—";
        const d = new Date(iso);
        return d.toLocaleString("vi-VN", {
            hour: "2-digit",
            minute: "2-digit",
            day: "2-digit",
            month: "2-digit",
            year: "numeric"
        });
    }

    function toast(message, isError = false) {
        let box = document.getElementById("dlv-toast-box");
        if (!box) {
            box = document.createElement("div");
            box.id = "dlv-toast-box";
            box.className = "dlv-toast-box";
            document.body.appendChild(box);
        }
        const el = document.createElement("div");
        el.className = "dlv-toast" + (isError ? " error" : "");
        el.textContent = message;
        box.appendChild(el);
        setTimeout(() => el.remove(), 3500);
    }

    async function request(path, options = {}) {
        const { headers, ...rest } = options;
        const isFormData = rest.body instanceof FormData;

        const res = await fetch(BASE_API + path, {
            credentials: "same-origin",
            ...rest,
            headers: isFormData
                ? headers
                : { "Content-Type": "application/json", ...(headers || {}) }
        });

        let payload = null;
        try {
            payload = await res.json();
        } catch {
            payload = { success: false, message: "Phản hồi không hợp lệ từ máy chủ." };
        }

        if (!res.ok || payload.success === false) {
            throw new Error(payload.message || `Lỗi HTTP ${res.status}`);
        }
        return payload;
    }

    function statusBadge(status, label) {
        return `<span class="dlv-badge dlv-badge-${escapeHtml(status)}">${escapeHtml(label || status)}</span>`;
    }

    function createSignaturePad(canvasId) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return null;

        const ctx = canvas.getContext("2d");
        let drawing = false;
        let hasStroke = false;

        function resize() {
            const rect = canvas.getBoundingClientRect();
            const dpr = window.devicePixelRatio || 1;
            canvas.width = Math.max(rect.width, 300) * dpr;
            canvas.height = Math.max(rect.height, 180) * dpr;
            ctx.scale(dpr, dpr);
            ctx.lineWidth = 2.2;
            ctx.lineCap = "round";
            ctx.strokeStyle = "#1e1e1e";
        }
        resize();

        function getPos(e) {
            const rect = canvas.getBoundingClientRect();
            return { x: e.clientX - rect.left, y: e.clientY - rect.top };
        }

        canvas.addEventListener("pointerdown", (e) => {
            drawing = true;
            const pos = getPos(e);
            ctx.beginPath();
            ctx.moveTo(pos.x, pos.y);
            canvas.setPointerCapture(e.pointerId);
        });

        canvas.addEventListener("pointermove", (e) => {
            if (!drawing) return;
            const pos = getPos(e);
            ctx.lineTo(pos.x, pos.y);
            ctx.stroke();
            hasStroke = true;
        });

        canvas.addEventListener("pointerup", () => { drawing = false; });
        canvas.addEventListener("pointercancel", () => { drawing = false; });

        return {
            clear() {
                ctx.clearRect(0, 0, canvas.width, canvas.height);
                hasStroke = false;
            },
            isEmpty() { return !hasStroke; },
            toDataUrl() { return canvas.toDataURL("image/png"); }
        };
    }

    return { escapeHtml, formatVnd, formatDateTime, toast, request, statusBadge, createSignaturePad };
})();