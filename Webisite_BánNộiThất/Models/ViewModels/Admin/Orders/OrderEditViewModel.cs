using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Website_BánNộiThất.Areas.Admin.ViewModels.Orders;

public class OrderEditViewModel
{
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public DateTime NgayTao { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn trạng thái đơn hàng.")]
    [Range(0, 7, ErrorMessage = "Trạng thái đơn hàng không hợp lệ.")]
    [Display(Name = "Trạng thái đơn hàng")]
    public byte TrangThaiDon { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn trạng thái thanh toán.")]
    [Range(0, 3, ErrorMessage = "Trạng thái thanh toán không hợp lệ.")]
    [Display(Name = "Trạng thái thanh toán")]
    public byte TrangThaiThanhToan { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    [StringLength(500, ErrorMessage = "Lý do hủy tối đa 500 ký tự.")]
    [Display(Name = "Lý do hủy (bắt buộc nếu chọn Đã hủy)")]
    public string? LyDoHuy { get; set; }

    public List<SelectListItem> DanhSachTrangThaiDon { get; set; } = new();
    public List<SelectListItem> DanhSachTrangThaiThanhToan { get; set; } = new();
}
