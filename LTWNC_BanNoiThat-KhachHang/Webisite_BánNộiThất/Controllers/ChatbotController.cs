using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

public class ChatbotController : Controller
{
    private readonly FurniturioDbContext _db;

    public ChatbotController(FurniturioDbContext db)
    {
        _db = db;
    }

    public record ChatRequest(string Message);

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] ChatRequest req)
    {
        var q = (req.Message ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(q))
            return Json(new { reply = "Xin chào! Tôi là trợ lý ảo Furniturio. Bạn cần tư vấn về sản phẩm, mã giảm giá, bảo hành hay tra cứu đơn hàng?" });

        if (q.Contains("giảm") || q.Contains("khuyến mãi") || q.Contains("voucher") || q.Contains("mã"))
        {
            var promos = await _db.KhuyenMais.Where(k => k.HoatDong && k.NgayKetThuc >= DateTime.Now).ToListAsync();
            if (promos.Any())
            {
                var p = promos.First();
                return Json(new { reply = $"Hiện Furniturio đang có mã <b>{Encode(p.MaCode)}</b> ({Encode(p.MoTa)}) áp dụng cho đơn từ {p.DonToiThieu:N0}đ. Bạn có thể nhập mã này ngay tại bước Thanh toán!" });
            }
        }

        if (q.Contains("đơn") || q.Contains("giao") || q.Contains("vận chuyển"))
        {
            var userId = AuthService.GetCurrentUserId(User);
            if (userId.HasValue && User.IsInRole("KhachHang"))
            {
                var latest = await _db.DonHangs
                    .Where(o => o.MaKhachHang == userId.Value)
                    .OrderByDescending(o => o.NgayTao)
                    .FirstOrDefaultAsync();
                if (latest != null)
                {
                    return Json(new { reply = $"Đơn hàng gần nhất của bạn là <b>#{Encode(latest.SoDonHang)}</b> ({latest.TongTien:N0}đ) — Trạng thái: <b>{Encode(OrderWorkflowService.GetOrderStatusLabel(latest.TrangThaiDon))}</b>. Bạn có thể xem chi tiết trong mục Quản lý đơn hàng!" });
                }
            }
            return Json(new { reply = "Furniturio hỗ trợ <b>Giao hàng tiêu chuẩn miễn phí</b> (2–4 ngày) và <b>Giao hàng nhanh</b> (+40.000đ, 1–2 ngày). Hỗ trợ COD, Chuyển khoản, MoMo và ZaloPay." });
        }

        if (q.Contains("bảo hành") || q.Contains("đổi trả"))
        {
            return Json(new { reply = "Tất cả sản phẩm nội thất tại Furniturio đều được <b>bảo hành chính hãng tối thiểu 12 tháng</b> và hỗ trợ đổi trả trong 7 ngày nếu có lỗi kỹ thuật." });
        }

        // Product search fallback
        var matched = await _db.SanPhams
            .Where(p => p.TrangThai == 1 && (p.TenSanPham.ToLower().Contains(q) || (p.ChatLieu != null && p.ChatLieu.ToLower().Contains(q))))
            .Take(3)
            .ToListAsync();

        if (!matched.Any() && (q.Contains("sofa") || q.Contains("ghế") || q.Contains("bàn") || q.Contains("giường") || q.Contains("tủ") || q.Contains("đèn")))
        {
            var kw = new[] { "sofa", "ghế", "bàn", "giường", "tủ", "đèn" }.First(k => q.Contains(k));
            matched = await _db.SanPhams
                .Where(p => p.TrangThai == 1 && p.TenSanPham.ToLower().Contains(kw))
                .Take(3)
                .ToListAsync();
        }

        if (matched.Any())
        {
            var lines = string.Join("<br>", matched.Select(m => $"• <a href='/Products/Detail/{m.MaSanPham}' style='color:#006436;font-weight:600'>{Encode(m.TenSanPham)}</a> — {m.GiaBanCuoi:N0}đ"));
            return Json(new { reply = $"Tôi tìm thấy các sản phẩm phù hợp cho bạn:<br>{lines}" });
        }

        return Json(new { reply = "Cảm ơn bạn đã liên hệ Furniturio! Bạn có thể gõ tên sản phẩm (ví dụ: <i>sofa, ghế, bàn ăn, giường</i>), hỏi về <i>mã giảm giá</i>, <i>bảo hành</i> hoặc <i>kiểm tra đơn hàng</i> nhé." });
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
