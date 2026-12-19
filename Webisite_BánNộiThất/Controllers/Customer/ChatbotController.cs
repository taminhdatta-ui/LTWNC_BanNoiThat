using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

public class ChatbotController : Controller
{
    private readonly FurniturioDbContext _db;
    private const string SessionCartKey = "FURNITURIO_CART";

    public ChatbotController(FurniturioDbContext db)
    {
        _db = db;
    }

    public record ChatRequest(string Message);

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] ChatRequest req)
    {
        var rawMessage = (req.Message ?? "").Trim();
        var q = rawMessage.ToLowerInvariant();
        if (string.IsNullOrEmpty(q))
            return Json(new { reply = "Xin chào! Tôi là trợ lý ảo Furniturio. Bạn cần tư vấn về sản phẩm, mã giảm giá, bảo hành hay tra cứu đơn hàng?" });

        // Instant order command: "đặt ngay <tên sản phẩm>" or "mua ngay <tên sản phẩm>"
        var orderMatch = Regex.Match(rawMessage, @"(?:đặt\s*ngay|mua\s*ngay)\s*(.+)$", RegexOptions.IgnoreCase);
        if (orderMatch.Success)
        {
            var productQuery = orderMatch.Groups[1].Value.Trim().Trim('"', '\'', '“', '”', '.', '!', '?').Trim();
            if (string.IsNullOrWhiteSpace(productQuery))
            {
                return Json(new { reply = "Vui lòng nhập tên sản phẩm sau lệnh <b>đặt ngay</b> (ví dụ: <i>đặt ngay \"Sofa góc chữ L Milano\"</i>)." });
            }

            var lowerQuery = productQuery.ToLowerInvariant();
            var candidates = await _db.SanPhams
                .Include(p => p.TonKhos)
                .Where(p => p.TrangThai == 1 && p.TenSanPham.ToLower().Contains(lowerQuery))
                .ToListAsync();

            var product = candidates
                .OrderByDescending(p => string.Equals(p.TenSanPham.Trim(), productQuery, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(p => p.TenSanPham.StartsWith(productQuery, StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();

            if (product == null)
            {
                return Json(new { reply = $"Tôi không tìm thấy sản phẩm nào khớp với <b>{Encode(productQuery)}</b>. Bạn thử kiểm tra lại tên sản phẩm nhé!" });
            }

            int stock = product.TonKhos.Sum(t => t.SoLuongKhaDung);
            if (stock < 1)
            {
                return Json(new { reply = $"Rất tiếc, sản phẩm <b>{Encode(product.TenSanPham)}</b> hiện tạm hết hàng." });
            }

            var currentUserId = AuthService.GetCurrentUserId(User);
            if (currentUserId.HasValue && User.IsInRole("KhachHang"))
            {
                var cart = await _db.GioHangs.FirstOrDefaultAsync(g => g.MaKhachHang == currentUserId.Value);
                if (cart == null)
                {
                    cart = new GioHang { MaKhachHang = currentUserId.Value, NgayCapNhat = DateTime.Now };
                    _db.GioHangs.Add(cart);
                    await _db.SaveChangesAsync();
                }

                var line = await _db.ChiTietGioHangs.FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == product.MaSanPham);
                if (line == null)
                {
                    _db.ChiTietGioHangs.Add(new ChiTietGioHang
                    {
                        MaGioHang = cart.MaGioHang,
                        MaSanPham = product.MaSanPham,
                        SoLuong = 1,
                        NgayThem = DateTime.Now
                    });
                }
                else
                {
                    line.SoLuong = Math.Min(line.SoLuong + 1, stock);
                }

                cart.NgayCapNhat = DateTime.Now;
                await _db.SaveChangesAsync();
            }
            else
            {
                var json = HttpContext.Session.GetString(SessionCartKey);
                var sessionCart = string.IsNullOrEmpty(json)
                    ? new Dictionary<int, int>()
                    : JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new Dictionary<int, int>();

                sessionCart[product.MaSanPham] = Math.Min(sessionCart.GetValueOrDefault(product.MaSanPham) + 1, stock);
                HttpContext.Session.SetString(SessionCartKey, JsonSerializer.Serialize(sessionCart));
            }

            return Json(new
            {
                reply = $"Đã thêm <b>{Encode(product.TenSanPham)}</b> vào giỏ hàng. Đang chuyển bạn đến trang thanh toán...",
                redirectUrl = Url.Action("Checkout", "Cart")
            });
        }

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

        return Json(new { reply = "Cảm ơn bạn đã liên hệ Furniturio! Bạn có thể gõ tên sản phẩm (ví dụ: <i>sofa, ghế, bàn ăn, giường</i>), nhắn <i>đặt ngay \"Tên sản phẩm\"</i> để thanh toán nhanh, hoặc hỏi về <i>mã giảm giá</i>, <i>bảo hành</i> nhé." });
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
